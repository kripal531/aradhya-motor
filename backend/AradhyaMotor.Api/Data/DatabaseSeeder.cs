using AradhyaMotor.Api.Domain;
using AradhyaMotor.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AradhyaMotor.Api.Data;

public static class DatabaseSeeder
{
    public static BusinessSettings DefaultSettings() => new()
    {
        BusinessName = "Aradhya Motor",
        OwnerName = "Chirag Arya",
        Phone = "7357283999",
        WhatsAppNumber = "917357283999",
        Address = "Bajaj Lion Motor, near Reliance Petrol Pump, Bildi, Dungarpur, Rajasthan",
        OpeningHours = "Mon–Sat: 9:30 AM – 7:30 PM · Sunday: 10:00 AM – 2:00 PM",
        MapUrl = "https://www.google.com/maps/search/?api=1&query=Bajaj+Lion+Motor+Bildi+Dungarpur+Rajasthan",
        HeroTitle = "Second-hand autos & three-wheelers in Dungarpur",
        HeroSubtitle = "Checked, fairly priced pre-owned autos and three-wheelers. Visit us at Bildi or call Chirag Arya directly for details and inspection.",
        AboutText =
            "Aradhya Motor is a Dungarpur-based dealer of pre-owned autos and three-wheelers, run by Chirag Arya from Bajaj Lion Motor, Bildi.\n\n" +
            "We help drivers and small business owners find a dependable vehicle at a fair price. Every vehicle can be inspected in person before you decide, and we are happy to answer questions about its history, papers and condition.\n\n" +
            "Call or WhatsApp us to ask about any vehicle, book a visit, or tell us what you are looking for.",
        PrivacyContent =
            "Aradhya Motor respects your privacy.\n\n" +
            "What we collect: when you send an enquiry we store your name, phone number, message and the vehicle you asked about.\n\n" +
            "How we use it: only to reply to your enquiry about our vehicles. We do not sell or share your details with third parties.\n\n" +
            "Retention: enquiries are kept for our business records and can be deleted on request. To ask for deletion, call or WhatsApp us.",
        TermsContent =
            "Vehicle information on this website is provided in good faith but may change without notice. Prices, availability, kilometres and other specifications should be confirmed with Aradhya Motor before purchase.\n\n" +
            "All vehicles are pre-owned and sold as inspected. Customers are encouraged to inspect the vehicle and verify documents (RC, insurance, permits) before payment.\n\n" +
            "A listing on this website is not a binding offer. A sale is final only after both parties agree in person and complete the paperwork.",
        ShowReservedPublicly = true,
        ShowSoldArchive = false,
        UpdatedAt = DateTime.UtcNow,
    };

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var db = services.GetRequiredService<AppDbContext>();

        if (!await db.BusinessSettings.AnyAsync())
        {
            db.BusinessSettings.Add(DefaultSettings());
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded default business settings.");
        }

        if (!await db.AdminUsers.AnyAsync())
        {
            var userName = config["SeedAdmin:UserName"];
            var password = config["SeedAdmin:Password"];
            var email = config["SeedAdmin:Email"] ?? $"{userName}@aradhyamotor.local";
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("No admin account exists. Create one with: dotnet run -- create-admin <username> <email> <password>  " +
                                  "or set SeedAdmin:UserName / SeedAdmin:Password via user-secrets or environment variables.");
            }
            else
            {
                await UpsertAdminAsync(services, userName, email, password);
                logger.LogInformation("Seeded first admin account '{UserName}'.", userName);
            }
        }

        if (config.GetValue<bool>("Seed:DemoData") && !await db.VehicleListings.AnyAsync())
        {
            await SeedDemoListingsAsync(db);
            logger.LogInformation("Seeded demo vehicle listings (Seed:DemoData=true).");
        }
    }

    public static async Task UpsertAdminAsync(IServiceProvider services, string userName, string email, string password)
    {
        if (password.Length < 10) throw new ArgumentException("Admin password must be at least 10 characters.");
        var db = services.GetRequiredService<AppDbContext>();
        var hasher = services.GetRequiredService<IPasswordHasher<AdminUser>>();
        var now = DateTime.UtcNow;
        var user = await db.AdminUsers.FirstOrDefaultAsync(u => u.UserName.ToLower() == userName.ToLower());
        if (user is null)
        {
            user = new AdminUser { UserName = userName, Email = email, Role = Roles.Admin, CreatedAt = now };
            db.AdminUsers.Add(user);
        }
        user.Email = email;
        user.IsActive = true;
        user.PasswordHash = hasher.HashPassword(user, password);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAt = now;
        await db.SaveChangesAsync();
    }

    private static async Task SeedDemoListingsAsync(AppDbContext db)
    {
        var now = DateTime.UtcNow;
        var demo = new[]
        {
            new VehicleListing { Title = "Bajaj RE Compact 4S Auto", VehicleType = VehicleType.Auto, Make = "Bajaj", Model = "RE Compact", Variant = "4S", ModelYear = 2019, RegistrationYear = 2019, Price = 145000, IsNegotiable = true, KilometresDriven = 62000, FuelType = FuelType.CNG, Transmission = TransmissionType.Manual, OwnerCount = 1, Condition = VehicleCondition.Good, Colour = "Green & Yellow", RegistrationLocation = "Dungarpur (RJ-12)", Description = "Single owner, regularly serviced. New tyres, permit valid. Papers complete.", Status = ListingStatus.Available, IsFeatured = true },
            new VehicleListing { Title = "Piaggio Ape City Plus", VehicleType = VehicleType.ThreeWheeler, Make = "Piaggio", Model = "Ape City Plus", ModelYear = 2020, RegistrationYear = 2020, Price = 165000, IsNegotiable = true, KilometresDriven = 48000, FuelType = FuelType.Diesel, Transmission = TransmissionType.Manual, OwnerCount = 1, Condition = VehicleCondition.Excellent, Colour = "Yellow", RegistrationLocation = "Dungarpur (RJ-12)", Description = "Well maintained passenger three-wheeler. Insurance valid.", Status = ListingStatus.Available, IsFeatured = true },
            new VehicleListing { Title = "Mahindra Alfa Load Plus", VehicleType = VehicleType.ThreeWheeler, Make = "Mahindra", Model = "Alfa Load Plus", ModelYear = 2018, RegistrationYear = 2018, Price = 120000, IsNegotiable = false, KilometresDriven = 91000, FuelType = FuelType.Diesel, Transmission = TransmissionType.Manual, OwnerCount = 2, Condition = VehicleCondition.Fair, Colour = "Blue", RegistrationLocation = "Udaipur (RJ-27)", Description = "Goods carrier, strong engine. Body needs minor paint work.", Status = ListingStatus.Available },
            new VehicleListing { Title = "Bajaj Maxima Z Auto", VehicleType = VehicleType.Auto, Make = "Bajaj", Model = "Maxima Z", ModelYear = 2021, RegistrationYear = 2021, Price = 185000, IsNegotiable = true, KilometresDriven = 35000, FuelType = FuelType.Diesel, Transmission = TransmissionType.Manual, OwnerCount = 1, Condition = VehicleCondition.Excellent, Colour = "Green", RegistrationLocation = "Dungarpur (RJ-12)", Status = ListingStatus.Reserved },
            new VehicleListing { Title = "TVS King Duramax", VehicleType = VehicleType.Auto, Make = "TVS", Model = "King Duramax", ModelYear = 2017, Price = 95000, IsNegotiable = true, KilometresDriven = 110000, FuelType = FuelType.Petrol, OwnerCount = 2, Condition = VehicleCondition.Good, Status = ListingStatus.Draft },
        };

        foreach (var v in demo)
        {
            v.CreatedAt = v.UpdatedAt = now;
            if (v.Status != ListingStatus.Draft) v.PublishedAt = now;
            v.ListingCode = "TMP-" + Guid.NewGuid().ToString("N")[..12];
            v.Slug = "tmp-" + Guid.NewGuid().ToString("N");
            v.StatusHistory.Add(new ListingStatusHistory { NewStatus = v.Status, ChangedAt = now, Notes = "Demo data" });
            db.VehicleListings.Add(v);
        }
        await db.SaveChangesAsync();
        foreach (var v in demo)
        {
            v.ListingCode = $"AM{v.Id:D4}";
            v.Slug = VehicleService.BuildSlug(v.Title, v.ListingCode);
        }
        await db.SaveChangesAsync();
    }
}
