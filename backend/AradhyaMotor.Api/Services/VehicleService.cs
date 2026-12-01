using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using AradhyaMotor.Api.Data;
using AradhyaMotor.Api.Domain;
using AradhyaMotor.Api.Dtos;
using AradhyaMotor.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AradhyaMotor.Api.Services;

public interface IVehicleService
{
    // Public
    Task<PagedResult<VehicleSummaryDto>> SearchPublicAsync(PublicVehicleQuery q, CancellationToken ct);
    Task<IReadOnlyList<VehicleSummaryDto>> GetFeaturedAsync(int limit, CancellationToken ct);
    Task<VehicleDetailDto> GetPublicAsync(string idOrSlug, CancellationToken ct);
    Task<VehicleFilterOptionsDto> GetFilterOptionsAsync(CancellationToken ct);
    Task<IReadOnlyList<(string Slug, DateTime UpdatedAt)>> GetSitemapEntriesAsync(CancellationToken ct);

    // Admin
    Task<PagedResult<VehicleSummaryDto>> SearchAdminAsync(AdminVehicleQuery q, CancellationToken ct);
    Task<AdminVehicleDto> GetAdminAsync(int id, CancellationToken ct);
    Task<AdminVehicleDto> CreateAsync(VehicleUpsertRequest req, int adminId, CancellationToken ct);
    Task<AdminVehicleDto> UpdateAsync(int id, VehicleUpsertRequest req, int adminId, CancellationToken ct);
    Task<AdminVehicleDto> ChangeStatusAsync(int id, ListingStatus status, string? notes, int adminId, CancellationToken ct);
    Task<AdminVehicleDto> SetArchivedAsync(int id, bool archived, int adminId, CancellationToken ct);
    Task SoftDeleteAsync(int id, int adminId, CancellationToken ct);
    Task<IReadOnlyList<StatusHistoryDto>> GetHistoryAsync(int id, CancellationToken ct);
    Task<DashboardCountsDto> GetCountsAsync(CancellationToken ct);

    // Images
    Task<IReadOnlyList<ImageDto>> AddImagesAsync(int id, IFormFileCollection files, int adminId, CancellationToken ct);
    Task<IReadOnlyList<ImageDto>> DeleteImageAsync(int id, int imageId, int adminId, CancellationToken ct);
    Task<IReadOnlyList<ImageDto>> ReorderImagesAsync(int id, List<int> imageIds, int adminId, CancellationToken ct);
    Task<IReadOnlyList<ImageDto>> SetCoverAsync(int id, int imageId, int adminId, CancellationToken ct);
}

public class VehicleService(
    AppDbContext db,
    ISettingsService settings,
    IImageStorage storage,
    IActivityLogger activity,
    IOptions<StorageOptions> storageOptions) : IVehicleService
{
    private const int MaxPageSize = 60;

    // ---------- Projections ----------

    private static readonly Expression<Func<VehicleListing, VehicleSummaryDto>> SummaryProjection = v => new VehicleSummaryDto(
        v.Id, v.ListingCode, v.Slug, v.Title, v.VehicleType, v.Make, v.Model, v.ModelYear, v.Price, v.IsNegotiable,
        v.KilometresDriven, v.FuelType, v.Status, v.IsFeatured,
        v.Images.OrderByDescending(i => i.IsCover).ThenBy(i => i.DisplayOrder).Select(i => i.ImageUrl).FirstOrDefault(),
        v.PublishedAt, v.CreatedAt, v.IsArchived);

    private static List<ImageDto> MapImages(IEnumerable<VehicleImage> images, bool includeName) => images
        .OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id)
        .Select(i => new ImageDto(i.Id, i.ImageUrl, i.IsCover, i.DisplayOrder, includeName ? i.OriginalFileName : null))
        .ToList();

    private static AdminVehicleDto ToAdminDto(VehicleListing v) => new(
        v.Id, v.ListingCode, v.Slug, v.Title, v.VehicleType, v.Make, v.Model, v.Variant, v.ModelYear, v.RegistrationYear,
        v.Price, v.IsNegotiable, v.KilometresDriven, v.FuelType, v.Transmission, v.OwnerCount, v.Condition,
        v.Colour, v.RegistrationLocation, v.Description, v.InternalNotes, v.Status, v.IsFeatured, v.IsArchived,
        v.CreatedAt, v.UpdatedAt, v.PublishedAt, v.SoldAt, v.ArchivedAt,
        v.CreatedByAdmin?.UserName, v.UpdatedByAdmin?.UserName, MapImages(v.Images, includeName: true));

    // ---------- Public ----------

    private async Task<IQueryable<VehicleListing>> PublicBaseAsync(bool soldArchive, CancellationToken ct)
    {
        var s = await settings.GetEntityAsync(ct);
        var q = db.VehicleListings.AsNoTracking().Where(v => !v.IsDeleted && !v.IsArchived);
        if (soldArchive)
        {
            if (!s.ShowSoldArchive) return q.Where(_ => false);
            return q.Where(v => v.Status == ListingStatus.Sold);
        }
        return s.ShowReservedPublicly
            ? q.Where(v => v.Status == ListingStatus.Available || v.Status == ListingStatus.Reserved)
            : q.Where(v => v.Status == ListingStatus.Available);
    }

    public async Task<PagedResult<VehicleSummaryDto>> SearchPublicAsync(PublicVehicleQuery p, CancellationToken ct)
    {
        var q = await PublicBaseAsync(string.Equals(p.View, "sold", StringComparison.OrdinalIgnoreCase), ct);

        if (!string.IsNullOrWhiteSpace(p.Q))
        {
            var pattern = LikePattern(p.Q);
            q = q.Where(v => EF.Functions.ILike(v.Title, pattern, "\\")
                          || EF.Functions.ILike(v.Make ?? "", pattern, "\\")
                          || EF.Functions.ILike(v.Model ?? "", pattern, "\\")
                          || EF.Functions.ILike(v.Variant ?? "", pattern, "\\")
                          || EF.Functions.ILike(v.ListingCode, pattern, "\\"));
        }
        if (p.VehicleType.HasValue) q = q.Where(v => v.VehicleType == p.VehicleType);
        if (p.MinPrice.HasValue) q = q.Where(v => v.Price >= p.MinPrice);
        if (p.MaxPrice.HasValue) q = q.Where(v => v.Price <= p.MaxPrice);
        if (!string.IsNullOrWhiteSpace(p.Make)) q = q.Where(v => v.Make != null && v.Make.ToLower() == p.Make.Trim().ToLower());
        if (!string.IsNullOrWhiteSpace(p.Model)) q = q.Where(v => v.Model != null && v.Model.ToLower() == p.Model.Trim().ToLower());
        if (p.MinYear.HasValue) q = q.Where(v => v.ModelYear >= p.MinYear);
        if (p.MaxYear.HasValue) q = q.Where(v => v.ModelYear <= p.MaxYear);
        if (p.FuelType.HasValue) q = q.Where(v => v.FuelType == p.FuelType);
        if (p.Transmission.HasValue) q = q.Where(v => v.Transmission == p.Transmission);
        if (p.Condition.HasValue) q = q.Where(v => v.Condition == p.Condition);

        q = p.Sort switch
        {
            "price_asc" => q.OrderBy(v => v.Price).ThenByDescending(v => v.Id),
            "price_desc" => q.OrderByDescending(v => v.Price).ThenByDescending(v => v.Id),
            _ => q.OrderByDescending(v => v.PublishedAt ?? v.CreatedAt).ThenByDescending(v => v.Id),
        };

        return await PageAsync(q, p.Page, p.PageSize, ct);
    }

    public async Task<IReadOnlyList<VehicleSummaryDto>> GetFeaturedAsync(int limit, CancellationToken ct)
    {
        limit = Math.Clamp(limit, 1, 24);
        var q = await PublicBaseAsync(false, ct);
        return await q.OrderByDescending(v => v.IsFeatured)
            .ThenBy(v => v.Status) // Available before Reserved
            .ThenByDescending(v => v.PublishedAt ?? v.CreatedAt)
            .Take(limit).Select(SummaryProjection).ToListAsync(ct);
    }

    public async Task<VehicleDetailDto> GetPublicAsync(string idOrSlug, CancellationToken ct)
    {
        var s = await settings.GetEntityAsync(ct);
        var q = db.VehicleListings.AsNoTracking().Include(v => v.Images)
            .Where(v => !v.IsDeleted && !v.IsArchived && v.Status != ListingStatus.Draft);

        var v = int.TryParse(idOrSlug, out var id)
            ? await q.FirstOrDefaultAsync(x => x.Id == id, ct)
            : await q.FirstOrDefaultAsync(x => x.Slug == idOrSlug.ToLower(), ct);

        if (v is null
            || (v.Status == ListingStatus.Reserved && !s.ShowReservedPublicly)
            || (v.Status == ListingStatus.Sold && !s.ShowSoldArchive))
            throw AppException.NotFound("Vehicle");

        return new VehicleDetailDto(v.Id, v.ListingCode, v.Slug, v.Title, v.VehicleType, v.Make, v.Model, v.Variant,
            v.ModelYear, v.RegistrationYear, v.Price, v.IsNegotiable, v.KilometresDriven, v.FuelType, v.Transmission,
            v.OwnerCount, v.Condition, v.Colour, v.RegistrationLocation, v.Description, v.Status, v.PublishedAt,
            MapImages(v.Images, includeName: false));
    }

    public async Task<VehicleFilterOptionsDto> GetFilterOptionsAsync(CancellationToken ct)
    {
        var q = await PublicBaseAsync(false, ct);
        var makes = await q.Where(v => v.Make != null && v.Make != "").Select(v => v.Make!).Distinct().OrderBy(x => x).ToListAsync(ct);
        var models = await q.Where(v => v.Model != null && v.Model != "").Select(v => v.Model!).Distinct().OrderBy(x => x).ToListAsync(ct);
        var minYear = await q.MinAsync(v => v.ModelYear, ct);
        var maxYear = await q.MaxAsync(v => v.ModelYear, ct);
        return new VehicleFilterOptionsDto(makes, models, minYear, maxYear);
    }

    public async Task<IReadOnlyList<(string Slug, DateTime UpdatedAt)>> GetSitemapEntriesAsync(CancellationToken ct)
    {
        var q = await PublicBaseAsync(false, ct);
        var rows = await q.Select(v => new { v.Slug, v.UpdatedAt }).ToListAsync(ct);
        return rows.Select(r => (r.Slug, r.UpdatedAt)).ToList();
    }

    // ---------- Admin ----------

    public async Task<PagedResult<VehicleSummaryDto>> SearchAdminAsync(AdminVehicleQuery p, CancellationToken ct)
    {
        var q = db.VehicleListings.AsNoTracking().Where(v => !v.IsDeleted);
        q = (p.Scope ?? "active").ToLowerInvariant() switch
        {
            "archived" => q.Where(v => v.IsArchived),
            "all" => q,
            _ => q.Where(v => !v.IsArchived),
        };
        if (!string.IsNullOrWhiteSpace(p.Q))
        {
            var pattern = LikePattern(p.Q);
            q = q.Where(v => EF.Functions.ILike(v.Title, pattern, "\\")
                          || EF.Functions.ILike(v.ListingCode, pattern, "\\")
                          || EF.Functions.ILike(v.Make ?? "", pattern, "\\")
                          || EF.Functions.ILike(v.Model ?? "", pattern, "\\"));
        }
        if (p.Status.HasValue) q = q.Where(v => v.Status == p.Status);
        if (p.VehicleType.HasValue) q = q.Where(v => v.VehicleType == p.VehicleType);
        if (p.From.HasValue)
        {
            var from = DateTime.SpecifyKind(p.From.Value.Date, DateTimeKind.Utc);
            q = q.Where(v => v.CreatedAt >= from);
        }
        if (p.To.HasValue)
        {
            var to = DateTime.SpecifyKind(p.To.Value.Date.AddDays(1), DateTimeKind.Utc);
            q = q.Where(v => v.CreatedAt < to);
        }

        q = p.Sort switch
        {
            "price_asc" => q.OrderBy(v => v.Price).ThenByDescending(v => v.Id),
            "price_desc" => q.OrderByDescending(v => v.Price).ThenByDescending(v => v.Id),
            "updated" => q.OrderByDescending(v => v.UpdatedAt),
            _ => q.OrderByDescending(v => v.CreatedAt).ThenByDescending(v => v.Id),
        };
        return await PageAsync(q, p.Page, p.PageSize, ct);
    }

    private async Task<VehicleListing> LoadAsync(int id, CancellationToken ct)
        => await db.VehicleListings
               .Include(v => v.Images)
               .Include(v => v.CreatedByAdmin)
               .Include(v => v.UpdatedByAdmin)
               .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted, ct)
           ?? throw AppException.NotFound("Vehicle");

    public async Task<AdminVehicleDto> GetAdminAsync(int id, CancellationToken ct) => ToAdminDto(await LoadAsync(id, ct));

    public async Task<AdminVehicleDto> CreateAsync(VehicleUpsertRequest req, int adminId, CancellationToken ct)
    {
        var status = req.Status ?? ListingStatus.Draft;
        if (status is not (ListingStatus.Draft or ListingStatus.Available))
            throw AppException.BadRequest("A new listing can only be saved as Draft or published as Available.");

        var now = DateTime.UtcNow;
        var v = new VehicleListing
        {
            ListingCode = "TMP-" + Guid.NewGuid().ToString("N")[..12],
            Slug = "tmp-" + Guid.NewGuid().ToString("N"),
            CreatedAt = now,
            CreatedByAdminId = adminId,
            Status = status,
        };
        Apply(v, req, adminId, now);
        if (status == ListingStatus.Available) v.PublishedAt = now;
        v.StatusHistory.Add(new ListingStatusHistory { NewStatus = status, ChangedAt = now, ChangedByAdminId = adminId, Notes = "Listing created" });

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.VehicleListings.Add(v);
        await db.SaveChangesAsync(ct);

        v.ListingCode = $"AM{v.Id:D4}";
        v.Slug = BuildSlug(v.Title, v.ListingCode);
        activity.Log(adminId, "Created", "VehicleListing", v.Id, $"{v.ListingCode} Â· {v.Title} ({status})");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await GetAdminAsync(v.Id, ct);
    }

    public async Task<AdminVehicleDto> UpdateAsync(int id, VehicleUpsertRequest req, int adminId, CancellationToken ct)
    {
        var v = await LoadAsync(id, ct);
        var now = DateTime.UtcNow;
        Apply(v, req, adminId, now);
        v.Slug = BuildSlug(v.Title, v.ListingCode);
        if (req.Status.HasValue && req.Status != v.Status)
            ApplyStatus(v, req.Status.Value, adminId, "Changed while editing", now);
        activity.Log(adminId, "Updated", "VehicleListing", v.Id, $"{v.ListingCode} Â· {v.Title}");
        await db.SaveChangesAsync(ct);
        return ToAdminDto(v);
    }

    public async Task<AdminVehicleDto> ChangeStatusAsync(int id, ListingStatus status, string? notes, int adminId, CancellationToken ct)
    {
        var v = await LoadAsync(id, ct);
        if (v.Status == status) return ToAdminDto(v);
        var old = v.Status;
        var now = DateTime.UtcNow;
        ApplyStatus(v, status, adminId, notes, now);
        v.UpdatedAt = now;
        v.UpdatedByAdminId = adminId;
        activity.Log(adminId, "StatusChanged", "VehicleListing", v.Id, $"{v.ListingCode}: {old} â†’ {status}");
        await db.SaveChangesAsync(ct);
        return ToAdminDto(v);
    }

    public async Task<AdminVehicleDto> SetArchivedAsync(int id, bool archived, int adminId, CancellationToken ct)
    {
        var v = await LoadAsync(id, ct);
        if (v.IsArchived == archived) return ToAdminDto(v);
        var now = DateTime.UtcNow;
        v.IsArchived = archived;
        v.ArchivedAt = archived ? now : null;
        v.UpdatedAt = now;
        v.UpdatedByAdminId = adminId;
        activity.Log(adminId, archived ? "Archived" : "Restored", "VehicleListing", v.Id, $"{v.ListingCode} Â· {v.Title}");
        await db.SaveChangesAsync(ct);
        return ToAdminDto(v);
    }

    public async Task SoftDeleteAsync(int id, int adminId, CancellationToken ct)
    {
        // Soft delete: the row, its images and its status history are kept for records.
        var v = await LoadAsync(id, ct);
        var now = DateTime.UtcNow;
        v.IsDeleted = true;
        v.DeletedAt = now;
        v.IsArchived = true;
        v.ArchivedAt ??= now;
        v.UpdatedAt = now;
        v.UpdatedByAdminId = adminId;
        activity.Log(adminId, "Deleted", "VehicleListing", v.Id, $"{v.ListingCode} Â· {v.Title}");
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<StatusHistoryDto>> GetHistoryAsync(int id, CancellationToken ct)
    {
        if (!await db.VehicleListings.AnyAsync(v => v.Id == id && !v.IsDeleted, ct)) throw AppException.NotFound("Vehicle");
        return await db.ListingStatusHistory.AsNoTracking()
            .Where(h => h.VehicleListingId == id)
            .OrderByDescending(h => h.ChangedAt).ThenByDescending(h => h.Id)
            .Select(h => new StatusHistoryDto(h.Id, h.OldStatus, h.NewStatus, h.ChangedByAdmin != null ? h.ChangedByAdmin.UserName : null, h.ChangedAt, h.Notes))
            .ToListAsync(ct);
    }

    public async Task<DashboardCountsDto> GetCountsAsync(CancellationToken ct)
    {
        var rows = await db.VehicleListings.AsNoTracking().Where(v => !v.IsDeleted)
            .GroupBy(v => new { v.IsArchived, v.Status })
            .Select(g => new { g.Key.IsArchived, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);
        int Active(ListingStatus s) => rows.Where(r => !r.IsArchived && r.Status == s).Sum(r => r.Count);
        var unread = await db.Enquiries.CountAsync(e => !e.IsRead, ct);
        return new DashboardCountsDto(
            Total: rows.Where(r => !r.IsArchived).Sum(r => r.Count),
            Available: Active(ListingStatus.Available),
            Reserved: Active(ListingStatus.Reserved),
            Sold: Active(ListingStatus.Sold),
            Draft: Active(ListingStatus.Draft),
            Archived: rows.Where(r => r.IsArchived).Sum(r => r.Count),
            UnreadEnquiries: unread);
    }

    // ---------- Images ----------

    public async Task<IReadOnlyList<ImageDto>> AddImagesAsync(int id, IFormFileCollection files, int adminId, CancellationToken ct)
    {
        var v = await LoadAsync(id, ct);
        if (files.Count == 0) throw AppException.BadRequest("Select at least one image.");
        var max = storageOptions.Value.MaxImagesPerListing;
        if (v.Images.Count + files.Count > max)
            throw AppException.BadRequest($"A listing can have at most {max} photos (it has {v.Images.Count}).");

        var saved = new List<StoredFile>();
        try
        {
            var order = v.Images.Count == 0 ? 0 : v.Images.Max(i => i.DisplayOrder) + 1;
            var hasCover = v.Images.Any(i => i.IsCover);
            foreach (var f in files)
            {
                var s = await storage.SaveVehicleImageAsync(v.Id, f, ct);
                saved.Add(s);
                v.Images.Add(new VehicleImage
                {
                    StoragePath = s.StoragePath,
                    ImageUrl = s.Url,
                    ContentType = s.ContentType,
                    FileSize = s.Size,
                    OriginalFileName = LocalImageStorage.SafeName(f.FileName),
                    DisplayOrder = order++,
                    IsCover = !hasCover,
                    CreatedAt = DateTime.UtcNow,
                });
                hasCover = true;
            }
            v.UpdatedAt = DateTime.UtcNow;
            v.UpdatedByAdminId = adminId;
            activity.Log(adminId, "PhotosAdded", "VehicleListing", v.Id, $"{v.ListingCode}: {files.Count} photo(s)");
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            // Don't leave orphaned files on disk if validation or the DB save fails part-way.
            foreach (var s in saved) storage.Delete(s.StoragePath);
            throw;
        }
        return MapImages(v.Images, true);
    }

    public async Task<IReadOnlyList<ImageDto>> DeleteImageAsync(int id, int imageId, int adminId, CancellationToken ct)
    {
        var v = await LoadAsync(id, ct);
        var img = v.Images.FirstOrDefault(i => i.Id == imageId) ?? throw AppException.NotFound("Image");
        v.Images.Remove(img);
        db.VehicleImages.Remove(img);

        var ordered = v.Images.OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id).ToList();
        for (var i = 0; i < ordered.Count; i++) ordered[i].DisplayOrder = i;
        if (img.IsCover && ordered.Count > 0) ordered[0].IsCover = true;

        v.UpdatedAt = DateTime.UtcNow;
        v.UpdatedByAdminId = adminId;
        activity.Log(adminId, "PhotoRemoved", "VehicleListing", v.Id, $"{v.ListingCode}: {img.OriginalFileName}");
        await db.SaveChangesAsync(ct);
        storage.Delete(img.StoragePath);
        return MapImages(v.Images, true);
    }

    public async Task<IReadOnlyList<ImageDto>> ReorderImagesAsync(int id, List<int> imageIds, int adminId, CancellationToken ct)
    {
        var v = await LoadAsync(id, ct);
        var existing = v.Images.Select(i => i.Id).ToHashSet();
        if (imageIds.Count != existing.Count || imageIds.Distinct().Count() != imageIds.Count || !imageIds.All(existing.Contains))
            throw AppException.BadRequest("The image list must contain every photo of this listing exactly once.");

        for (var i = 0; i < imageIds.Count; i++)
            v.Images.First(x => x.Id == imageIds[i]).DisplayOrder = i;
        v.UpdatedAt = DateTime.UtcNow;
        v.UpdatedByAdminId = adminId;
        await db.SaveChangesAsync(ct);
        return MapImages(v.Images, true);
    }

    public async Task<IReadOnlyList<ImageDto>> SetCoverAsync(int id, int imageId, int adminId, CancellationToken ct)
    {
        var v = await LoadAsync(id, ct);
        if (v.Images.All(i => i.Id != imageId)) throw AppException.NotFound("Image");
        foreach (var i in v.Images) i.IsCover = i.Id == imageId;
        v.UpdatedAt = DateTime.UtcNow;
        v.UpdatedByAdminId = adminId;
        activity.Log(adminId, "CoverChanged", "VehicleListing", v.Id, v.ListingCode);
        await db.SaveChangesAsync(ct);
        return MapImages(v.Images, true);
    }

    // ---------- Helpers ----------

    private static void Apply(VehicleListing v, VehicleUpsertRequest r, int adminId, DateTime now)
    {
        v.Title = r.Title.Trim();
        v.VehicleType = r.VehicleType!.Value;
        v.Make = Clean(r.Make);
        v.Model = Clean(r.Model);
        v.Variant = Clean(r.Variant);
        v.ModelYear = r.ModelYear;
        v.RegistrationYear = r.RegistrationYear;
        v.Price = decimal.Round(r.Price!.Value, 2);
        v.IsNegotiable = r.IsNegotiable;
        v.KilometresDriven = r.KilometresDriven;
        v.FuelType = r.FuelType;
        v.Transmission = r.Transmission;
        v.OwnerCount = r.OwnerCount;
        v.Condition = r.Condition;
        v.Colour = Clean(r.Colour);
        v.RegistrationLocation = Clean(r.RegistrationLocation);
        v.Description = Clean(r.Description);
        v.InternalNotes = Clean(r.InternalNotes);
        v.IsFeatured = r.IsFeatured;
        v.UpdatedAt = now;
        v.UpdatedByAdminId = adminId;
    }

    private void ApplyStatus(VehicleListing v, ListingStatus status, int adminId, string? notes, DateTime now)
    {
        var old = v.Status;
        v.Status = status;
        if (status is ListingStatus.Available or ListingStatus.Reserved) v.PublishedAt ??= now;
        if (status == ListingStatus.Sold) v.SoldAt = now;
        else if (old == ListingStatus.Sold) v.SoldAt = null; // reactivated
        db.ListingStatusHistory.Add(new ListingStatusHistory
        {
            VehicleListingId = v.Id,
            OldStatus = old,
            NewStatus = status,
            ChangedByAdminId = adminId,
            ChangedAt = now,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()[..Math.Min(notes.Trim().Length, 500)],
        });
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string LikePattern(string input)
    {
        var term = input.Trim();
        if (term.Length > 100) term = term[..100];
        term = term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        return $"%{term}%";
    }

    public static string BuildSlug(string title, string code)
    {
        var s = title.ToLowerInvariant().Normalize(NormalizationForm.FormKD);
        s = Regex.Replace(s, @"[^a-z0-9]+", "-").Trim('-');
        if (s.Length > 80) s = s[..80].TrimEnd('-');
        var c = code.ToLowerInvariant();
        return string.IsNullOrEmpty(s) ? c : $"{s}-{c}";
    }

    private static async Task<PagedResult<VehicleSummaryDto>> PageAsync(IQueryable<VehicleListing> q, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var total = await q.CountAsync(ct);
        var items = await q.Skip((page - 1) * pageSize).Take(pageSize).Select(SummaryProjection).ToListAsync(ct);
        return new PagedResult<VehicleSummaryDto>(items, page, pageSize, total);
    }
}

