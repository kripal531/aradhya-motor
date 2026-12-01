using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AradhyaMotor.Tests;

[Collection("api")]
public class ApiTests(ApiFactory f)
{
    // Smallest valid PNG (1x1 pixel).
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private static object NewVehicle(string title, string status = "Draft", decimal price = 150000) => new
    {
        title,
        vehicleType = "Auto",
        make = "Bajaj",
        model = "RE",
        modelYear = 2019,
        registrationYear = 2019,
        price,
        kilometresDriven = 40000,
        fuelType = "CNG",
        internalNotes = "SECRET-NOTE",
        status,
    };

    private static async Task<JsonElement> Json(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"{(int)res.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<JsonElement> CreateAsync(HttpClient admin, string title, string status = "Draft")
        => await Json(await admin.PostAsJsonAsync("/api/admin/vehicles", NewVehicle(title, status)));

    private static async Task<bool> PublicListContains(HttpClient c, int id)
    {
        var list = await Json(await c.GetAsync("/api/vehicles?pageSize=60"));
        return list.GetProperty("items").EnumerateArray().Any(x => x.GetProperty("id").GetInt32() == id);
    }

    private static Task<HttpResponseMessage> SetStatus(HttpClient admin, int id, string status)
        => admin.PatchAsJsonAsync($"/api/admin/vehicles/{id}/status", new { status, notes = "test" });

    // ---------------- Security ----------------

    [Theory]
    [InlineData("GET", "/api/admin/vehicles")]
    [InlineData("GET", "/api/admin/dashboard")]
    [InlineData("GET", "/api/admin/enquiries")]
    [InlineData("GET", "/api/admin/business-settings")]
    [InlineData("GET", "/api/admin/auth/me")]
    [InlineData("POST", "/api/admin/vehicles")]
    [InlineData("PUT", "/api/admin/vehicles/1")]
    [InlineData("PATCH", "/api/admin/vehicles/1/status")]
    [InlineData("DELETE", "/api/admin/vehicles/1")]
    [InlineData("POST", "/api/admin/vehicles/1/images")]
    [InlineData("PUT", "/api/admin/business-settings")]
    public async Task Admin_endpoints_reject_anonymous_callers(string method, string url)
    {
        var c = f.Anonymous();
        var req = new HttpRequestMessage(new HttpMethod(method), url);
        req.Headers.Add("X-Requested-With", "XMLHttpRequest");
        if (method != "GET") req.Content = JsonContent.Create(new { });
        var res = await c.SendAsync(req);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Login_with_wrong_password_fails_and_correct_password_works()
    {
        var c = f.Anonymous();
        c.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var bad = await c.PostAsJsonAsync("/api/admin/auth/login", new { userName = ApiFactory.AdminUser, password = "wrong-password" });
        Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);

        var good = await c.PostAsJsonAsync("/api/admin/auth/login", new { userName = ApiFactory.AdminUser, password = ApiFactory.AdminPassword });
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
        var cookie = string.Join(";", good.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);

        var me = await Json(await c.GetAsync("/api/admin/auth/me"));
        Assert.Equal(ApiFactory.AdminUser, me.GetProperty("userName").GetString());

        await c.PostAsync("/api/admin/auth/logout", null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/admin/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Unsafe_admin_requests_without_custom_header_are_rejected()
    {
        var c = f.Anonymous();
        var login = new HttpRequestMessage(HttpMethod.Post, "/api/admin/auth/login")
        {
            Content = JsonContent.Create(new { userName = ApiFactory.AdminUser, password = ApiFactory.AdminPassword }),
        };
        login.Headers.Add("X-Requested-With", "XMLHttpRequest");
        (await c.SendAsync(login)).EnsureSuccessStatusCode();

        // Signed in, but the request lacks the custom header (as a cross-site form post would).
        var res = await c.PostAsJsonAsync("/api/admin/vehicles", NewVehicle("No header"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    // ---------------- Inventory lifecycle ----------------

    [Fact]
    public async Task Draft_publish_sold_reactivate_archive_delete_lifecycle()
    {
        var admin = await f.AdminAsync();
        var pub = f.Anonymous();
        var before = await Json(await admin.GetAsync("/api/admin/dashboard"));
        var soldBefore = before.GetProperty("counts").GetProperty("sold").GetInt32();

        var v = await CreateAsync(admin, "Lifecycle Auto");
        var id = v.GetProperty("id").GetInt32();
        var slug = v.GetProperty("slug").GetString();
        Assert.StartsWith("AM", v.GetProperty("listingCode").GetString());
        Assert.Equal("Draft", v.GetProperty("status").GetString());

        // Draft is invisible to the public.
        Assert.False(await PublicListContains(pub, id));
        Assert.Equal(HttpStatusCode.NotFound, (await pub.GetAsync($"/api/vehicles/{slug}")).StatusCode);

        // Publish.
        await Json(await SetStatus(admin, id, "Available"));
        Assert.True(await PublicListContains(pub, id));
        var detail = await Json(await pub.GetAsync($"/api/vehicles/{slug}"));
        Assert.False(detail.TryGetProperty("internalNotes", out _));
        Assert.DoesNotContain("SECRET-NOTE", detail.GetRawText());

        // Mark sold -> disappears, dashboard count updates.
        var sold = await Json(await SetStatus(admin, id, "Sold"));
        Assert.NotEqual(JsonValueKind.Null, sold.GetProperty("soldAt").ValueKind);
        Assert.False(await PublicListContains(pub, id));
        Assert.Equal(HttpStatusCode.NotFound, (await pub.GetAsync($"/api/vehicles/{slug}")).StatusCode);
        var after = await Json(await admin.GetAsync("/api/admin/dashboard"));
        Assert.Equal(soldBefore + 1, after.GetProperty("counts").GetProperty("sold").GetInt32());

        // Reactivate.
        var re = await Json(await SetStatus(admin, id, "Available"));
        Assert.Equal(JsonValueKind.Null, re.GetProperty("soldAt").ValueKind);
        Assert.True(await PublicListContains(pub, id));

        // History records every change.
        var history = await Json(await admin.GetAsync($"/api/admin/vehicles/{id}/history"));
        Assert.Equal(4, history.GetArrayLength()); // created, ->Available, ->Sold, ->Available

        // Archive hides; restore brings back.
        await Json(await admin.PatchAsync($"/api/admin/vehicles/{id}/archive", null));
        Assert.False(await PublicListContains(pub, id));
        await Json(await admin.PatchAsync($"/api/admin/vehicles/{id}/restore", null));
        Assert.True(await PublicListContains(pub, id));

        // Delete is a soft delete: gone from UI/API, record kept.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/vehicles/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/admin/vehicles/{id}")).StatusCode);
        Assert.False(await PublicListContains(pub, id));
        Assert.True(f.WithDb(db => db.VehicleListings.Any(x => x.Id == id && x.IsDeleted)));
        Assert.True(f.WithDb(db => db.ListingStatusHistory.Count(h => h.VehicleListingId == id)) >= 4);
    }

    [Fact]
    public async Task Reserved_visibility_follows_business_setting()
    {
        var admin = await f.AdminAsync();
        var pub = f.Anonymous();
        var v = await CreateAsync(admin, "Reserved Auto", "Available");
        var id = v.GetProperty("id").GetInt32();
        await Json(await SetStatus(admin, id, "Reserved"));
        Assert.True(await PublicListContains(pub, id)); // default: show reserved

        var s = await Json(await admin.GetAsync("/api/admin/business-settings"));
        var dict = JsonSerializer.Deserialize<Dictionary<string, object?>>(s.GetRawText())!;
        dict["showReservedPublicly"] = false;
        await Json(await admin.PutAsJsonAsync("/api/admin/business-settings", dict));
        try
        {
            Assert.False(await PublicListContains(pub, id));
        }
        finally
        {
            dict["showReservedPublicly"] = true;
            await Json(await admin.PutAsJsonAsync("/api/admin/business-settings", dict));
        }
    }

    [Fact]
    public async Task Public_search_filters_and_sorts()
    {
        var admin = await f.AdminAsync();
        var pub = f.Anonymous();
        var tag = "Zq" + Guid.NewGuid().ToString("N")[..6];
        foreach (var (price, type) in new[] { (90000m, "Auto"), (210000m, "ThreeWheeler"), (150000m, "Auto") })
        {
            var body = new { title = $"{tag} {type} {price}", vehicleType = type, price, status = "Available", fuelType = "Diesel" };
            await Json(await admin.PostAsJsonAsync("/api/admin/vehicles", body));
        }

        var asc = await Json(await pub.GetAsync($"/api/vehicles?q={tag}&sort=price_asc"));
        var prices = asc.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("price").GetDecimal()).ToList();
        Assert.Equal(new[] { 90000m, 150000m, 210000m }, prices);

        var autosInRange = await Json(await pub.GetAsync($"/api/vehicles?q={tag}&vehicleType=Auto&minPrice=100000&maxPrice=200000"));
        Assert.Equal(1, autosInRange.GetProperty("totalCount").GetInt32());

        var paged = await Json(await pub.GetAsync($"/api/vehicles?q={tag}&pageSize=2&page=2"));
        Assert.Equal(3, paged.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, paged.GetProperty("totalPages").GetInt32());
        Assert.Equal(1, paged.GetProperty("items").GetArrayLength());
    }

    // ---------------- Validation ----------------

    [Fact]
    public async Task Invalid_vehicle_is_rejected_with_field_errors()
    {
        var admin = await f.AdminAsync();
        var res = await admin.PostAsJsonAsync("/api/admin/vehicles", new { title = "Ok title", vehicleType = "Auto", price = -1, kilometresDriven = -5 });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var body = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement;
        var errors = body.GetProperty("errors");
        Assert.True(errors.TryGetProperty("price", out _));
        Assert.True(errors.TryGetProperty("kilometresDriven", out _));

        var soldOnCreate = await admin.PostAsJsonAsync("/api/admin/vehicles", NewVehicle("Bad status", "Sold"));
        Assert.Equal(HttpStatusCode.BadRequest, soldOnCreate.StatusCode);
    }

    // ---------------- Images ----------------

    private static MultipartFormDataContent Files(params (byte[] bytes, string name, string type)[] files)
    {
        var form = new MultipartFormDataContent();
        foreach (var (bytes, name, type) in files)
        {
            var c = new ByteArrayContent(bytes);
            c.Headers.ContentType = new MediaTypeHeaderValue(type);
            form.Add(c, "files", name);
        }
        return form;
    }

    [Fact]
    public async Task Image_upload_cover_reorder_and_delete()
    {
        var admin = await f.AdminAsync();
        var pub = f.Anonymous();
        var v = await CreateAsync(admin, "Photo Auto", "Available");
        var id = v.GetProperty("id").GetInt32();

        // A text file pretending to be a JPG is refused (content is sniffed, not trusted).
        var fake = await admin.PostAsync($"/api/admin/vehicles/{id}/images", Files((System.Text.Encoding.UTF8.GetBytes("not an image at all"), "evil.jpg", "image/jpeg")));
        Assert.Equal(HttpStatusCode.BadRequest, fake.StatusCode);
        var exe = await admin.PostAsync($"/api/admin/vehicles/{id}/images", Files((Png, "photo.exe", "image/png")));
        Assert.Equal(HttpStatusCode.BadRequest, exe.StatusCode);

        var imgs = await Json(await admin.PostAsync($"/api/admin/vehicles/{id}/images", Files((Png, "a.png", "image/png"), (Png, "../../b.png", "image/png"))));
        Assert.Equal(2, imgs.GetArrayLength());
        var first = imgs[0];
        var second = imgs[1];
        Assert.True(first.GetProperty("isCover").GetBoolean());
        Assert.DoesNotContain("..", second.GetProperty("url").GetString());

        // File is actually served.
        var served = await pub.GetAsync(first.GetProperty("url").GetString());
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType?.MediaType);

        // Set second as cover -> public card uses it.
        var secondId = second.GetProperty("id").GetInt32();
        await Json(await admin.PatchAsync($"/api/admin/vehicles/{id}/images/{secondId}/cover", null));
        var list = await Json(await pub.GetAsync($"/api/vehicles?q=Photo%20Auto"));
        var card = list.GetProperty("items").EnumerateArray().First(x => x.GetProperty("id").GetInt32() == id);
        Assert.Equal(second.GetProperty("url").GetString(), card.GetProperty("coverImageUrl").GetString());

        // Reorder.
        var reordered = await Json(await admin.PatchAsJsonAsync($"/api/admin/vehicles/{id}/images/reorder", new { imageIds = new[] { secondId, first.GetProperty("id").GetInt32() } }));
        Assert.Equal(secondId, reordered.EnumerateArray().OrderBy(x => x.GetProperty("displayOrder").GetInt32()).First().GetProperty("id").GetInt32());

        // Deleting the cover promotes another photo; listing still works.
        var remaining = await Json(await admin.DeleteAsync($"/api/admin/vehicles/{id}/images/{secondId}"));
        Assert.Equal(1, remaining.GetArrayLength());
        Assert.True(remaining[0].GetProperty("isCover").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await pub.GetAsync($"/api/vehicles/{id}")).StatusCode);
    }

    // ---------------- Enquiries ----------------

    [Fact]
    public async Task Enquiries_are_validated_and_honeypot_spam_is_dropped()
    {
        var pub = f.Anonymous();
        var name = "Ramesh " + Guid.NewGuid().ToString("N")[..6];

        var bad = await pub.PostAsJsonAsync("/api/enquiries", new { customerName = name, phone = "12345", message = "Hello there" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var ok = await pub.PostAsJsonAsync("/api/enquiries", new { customerName = name, phone = "+91 9876543210", message = "Is the auto available?" });
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);

        var spam = await pub.PostAsJsonAsync("/api/enquiries", new { customerName = name + "bot", phone = "9876543210", message = "Buy cheap stuff", website = "http://spam" });
        Assert.Equal(HttpStatusCode.Created, spam.StatusCode);

        Assert.True(f.WithDb(db => db.Enquiries.Any(e => e.CustomerName == name && e.Phone == "9876543210")));
        Assert.False(f.WithDb(db => db.Enquiries.Any(e => e.CustomerName == name + "bot")));

        var admin = await f.AdminAsync();
        var list = await Json(await admin.GetAsync("/api/admin/enquiries?unread=true"));
        var item = list.GetProperty("items").EnumerateArray().First(x => x.GetProperty("customerName").GetString() == name);
        var updated = await Json(await admin.PatchAsJsonAsync($"/api/admin/enquiries/{item.GetProperty("id").GetInt32()}", new { status = "Contacted" }));
        Assert.True(updated.GetProperty("isRead").GetBoolean());
    }

    [Fact]
    public async Task Public_settings_and_health_are_available()
    {
        var pub = f.Anonymous();
        var s = await Json(await pub.GetAsync("/api/business-settings"));
        Assert.Equal("Aradhya Motor", s.GetProperty("businessName").GetString());
        Assert.Equal("7357283999", s.GetProperty("phone").GetString());
        Assert.Equal(HttpStatusCode.OK, (await pub.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await pub.GetAsync("/api/does-not-exist")).StatusCode);
    }
}
