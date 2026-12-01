using AradhyaMotor.Api.Data;
using AradhyaMotor.Api.Domain;
using AradhyaMotor.Api.Dtos;
using AradhyaMotor.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AradhyaMotor.Api.Services;

public interface IEnquiryService
{
    /// <summary>Returns null when the submission was silently discarded as spam.</summary>
    Task<int?> CreateAsync(EnquiryCreateRequest req, CancellationToken ct);
    Task<PagedResult<EnquiryDto>> SearchAsync(EnquiryQuery q, CancellationToken ct);
    Task<EnquiryDto> UpdateAsync(int id, EnquiryUpdateRequest req, int adminId, CancellationToken ct);
}

public class EnquiryService(AppDbContext db, IActivityLogger activity, ILogger<EnquiryService> logger) : IEnquiryService
{
    public async Task<int?> CreateAsync(EnquiryCreateRequest r, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(r.Website))
        {
            logger.LogInformation("Enquiry discarded by honeypot.");
            return null;
        }

        int? vehicleId = null;
        if (r.VehicleListingId.HasValue)
        {
            var exists = await db.VehicleListings.AnyAsync(v => v.Id == r.VehicleListingId && !v.IsDeleted && v.Status != ListingStatus.Draft, ct);
            if (!exists) throw AppException.BadRequest("The selected vehicle is not available.");
            vehicleId = r.VehicleListingId;
        }

        var phoneDigits = new string(r.Phone.Where(char.IsDigit).ToArray());
        var e = new Enquiry
        {
            VehicleListingId = vehicleId,
            CustomerName = r.CustomerName.Trim(),
            Phone = phoneDigits.Length > 10 ? phoneDigits[^10..] : phoneDigits,
            Message = r.Message.Trim(),
            CreatedAt = DateTime.UtcNow,
            Status = EnquiryStatus.New,
        };
        db.Enquiries.Add(e);
        await db.SaveChangesAsync(ct);
        return e.Id;
    }

    public async Task<PagedResult<EnquiryDto>> SearchAsync(EnquiryQuery p, CancellationToken ct)
    {
        var q = db.Enquiries.AsNoTracking();
        if (p.Unread == true) q = q.Where(e => !e.IsRead);
        if (p.Status.HasValue) q = q.Where(e => e.Status == p.Status);
        var page = Math.Max(1, p.Page);
        var size = Math.Clamp(p.PageSize, 1, 100);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(e => e.CreatedAt).ThenByDescending(e => e.Id)
            .Skip((page - 1) * size).Take(size)
            .Select(e => new EnquiryDto(e.Id, e.VehicleListingId,
                e.VehicleListing != null ? e.VehicleListing.Title : null,
                e.VehicleListing != null ? e.VehicleListing.ListingCode : null,
                e.CustomerName, e.Phone, e.Message, e.CreatedAt, e.IsRead, e.Status))
            .ToListAsync(ct);
        return new PagedResult<EnquiryDto>(items, page, size, total);
    }

    public async Task<EnquiryDto> UpdateAsync(int id, EnquiryUpdateRequest r, int adminId, CancellationToken ct)
    {
        var e = await db.Enquiries.Include(x => x.VehicleListing).FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw AppException.NotFound("Enquiry");
        if (r.IsRead.HasValue) e.IsRead = r.IsRead.Value;
        if (r.Status.HasValue)
        {
            e.Status = r.Status.Value;
            if (e.Status != EnquiryStatus.New) e.IsRead = true;
        }
        activity.Log(adminId, "Updated", "Enquiry", e.Id, $"{e.CustomerName}: {e.Status}{(e.IsRead ? ", read" : "")}");
        await db.SaveChangesAsync(ct);
        return new EnquiryDto(e.Id, e.VehicleListingId, e.VehicleListing?.Title, e.VehicleListing?.ListingCode,
            e.CustomerName, e.Phone, e.Message, e.CreatedAt, e.IsRead, e.Status);
    }
}
