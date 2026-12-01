using AradhyaMotor.Api.Data;
using AradhyaMotor.Api.Domain;
using AradhyaMotor.Api.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AradhyaMotor.Api.Services;

public interface ISettingsService
{
    Task<BusinessSettings> GetEntityAsync(CancellationToken ct);
    Task<PublicSettingsDto> GetPublicAsync(CancellationToken ct);
    Task<BusinessSettings> UpdateAsync(BusinessSettingsUpdateRequest req, int adminId, CancellationToken ct);
}

public class SettingsService(AppDbContext db, IMemoryCache cache, IActivityLogger activity) : ISettingsService
{
    private const string CacheKey = "business-settings";

    public async Task<BusinessSettings> GetEntityAsync(CancellationToken ct)
    {
        if (cache.TryGetValue(CacheKey, out BusinessSettings? cached) && cached is not null) return cached;
        var s = await db.BusinessSettings.AsNoTracking().OrderBy(x => x.Id).FirstOrDefaultAsync(ct)
                ?? DatabaseSeeder.DefaultSettings();
        cache.Set(CacheKey, s, TimeSpan.FromMinutes(5));
        return s;
    }

    public async Task<PublicSettingsDto> GetPublicAsync(CancellationToken ct)
    {
        var s = await GetEntityAsync(ct);
        return new PublicSettingsDto(s.BusinessName, s.OwnerName, s.Phone, s.WhatsAppNumber, s.Email, s.Address,
            s.OpeningHours, s.MapUrl, s.HeroTitle, s.HeroSubtitle, s.AboutText, s.PrivacyContent, s.TermsContent, s.ShowSoldArchive);
    }

    public async Task<BusinessSettings> UpdateAsync(BusinessSettingsUpdateRequest r, int adminId, CancellationToken ct)
    {
        var s = await db.BusinessSettings.OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
        if (s is null)
        {
            s = DatabaseSeeder.DefaultSettings();
            db.BusinessSettings.Add(s);
        }
        s.BusinessName = r.BusinessName.Trim();
        s.OwnerName = r.OwnerName.Trim();
        s.Phone = r.Phone.Trim();
        s.WhatsAppNumber = new string(r.WhatsAppNumber.Where(char.IsDigit).ToArray());
        s.Email = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim();
        s.Address = r.Address.Trim();
        s.OpeningHours = r.OpeningHours.Trim();
        s.MapUrl = string.IsNullOrWhiteSpace(r.MapUrl) ? null : r.MapUrl.Trim();
        s.HeroTitle = r.HeroTitle.Trim();
        s.HeroSubtitle = r.HeroSubtitle.Trim();
        s.AboutText = r.AboutText.Trim();
        s.PrivacyContent = r.PrivacyContent.Trim();
        s.TermsContent = r.TermsContent.Trim();
        s.ShowReservedPublicly = r.ShowReservedPublicly;
        s.ShowSoldArchive = r.ShowSoldArchive;
        s.UpdatedAt = DateTime.UtcNow;
        activity.Log(adminId, "Updated", "BusinessSettings", s.Id == 0 ? null : s.Id, "Business settings changed");
        await db.SaveChangesAsync(ct);
        cache.Remove(CacheKey);
        return s;
    }
}
