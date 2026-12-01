using System.ComponentModel.DataAnnotations;
using AradhyaMotor.Api.Domain;

namespace AradhyaMotor.Api.Dtos;

// ---------- Auth ----------

public class LoginRequest
{
    [Required, StringLength(50)] public string UserName { get; set; } = "";
    [Required, StringLength(200)] public string Password { get; set; } = "";
}

public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = "";

    [Required, StringLength(128, MinimumLength = 10, ErrorMessage = "New password must be at least 10 characters.")]
    public string NewPassword { get; set; } = "";
}

public record AdminMeDto(int Id, string UserName, string Email, string Role);

// ---------- Enquiries ----------

public class EnquiryCreateRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string CustomerName { get; set; } = "";

    // Indian mobile: optional +91 / 0 prefix, then 10 digits starting 6-9.
    [Required, RegularExpression(@"^(\+91[\s-]?|0)?[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit Indian mobile number.")]
    public string Phone { get; set; } = "";

    [Required, StringLength(2000, MinimumLength = 5)]
    public string Message { get; set; } = "";

    public int? VehicleListingId { get; set; }

    /// <summary>Honeypot. Real visitors never see or fill this field.</summary>
    public string? Website { get; set; }
}

public record EnquiryDto(int Id, int? VehicleListingId, string? VehicleTitle, string? VehicleCode,
    string CustomerName, string Phone, string Message, DateTime CreatedAt, bool IsRead, EnquiryStatus Status);

public class EnquiryUpdateRequest
{
    public bool? IsRead { get; set; }
    public EnquiryStatus? Status { get; set; }
}

public class EnquiryQuery
{
    public bool? Unread { get; set; }
    public EnquiryStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

// ---------- Settings ----------

public record PublicSettingsDto(string BusinessName, string OwnerName, string Phone, string WhatsAppNumber,
    string? Email, string Address, string OpeningHours, string? MapUrl, string HeroTitle, string HeroSubtitle,
    string AboutText, string PrivacyContent, string TermsContent, bool ShowSoldArchive);

public class BusinessSettingsUpdateRequest
{
    [Required, StringLength(100)] public string BusinessName { get; set; } = "";
    [Required, StringLength(100)] public string OwnerName { get; set; } = "";

    [Required, RegularExpression(@"^(\+91[\s-]?)?[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit Indian mobile number.")]
    public string Phone { get; set; } = "";

    [Required, RegularExpression(@"^(\+?91)?[6-9]\d{9}$", ErrorMessage = "Enter a valid WhatsApp number (10 digits, optional 91 prefix).")]
    public string WhatsAppNumber { get; set; } = "";

    [EmailAddress, StringLength(200)] public string? Email { get; set; }
    [Required, StringLength(300)] public string Address { get; set; } = "";
    [Required, StringLength(300)] public string OpeningHours { get; set; } = "";
    [Url, StringLength(500)] public string? MapUrl { get; set; }
    [Required, StringLength(150)] public string HeroTitle { get; set; } = "";
    [Required, StringLength(300)] public string HeroSubtitle { get; set; } = "";
    [Required, StringLength(5000)] public string AboutText { get; set; } = "";
    [Required, StringLength(10000)] public string PrivacyContent { get; set; } = "";
    [Required, StringLength(10000)] public string TermsContent { get; set; } = "";
    public bool ShowReservedPublicly { get; set; }
    public bool ShowSoldArchive { get; set; }
}

// ---------- Dashboard / activity ----------

public record DashboardCountsDto(int Total, int Available, int Reserved, int Sold, int Draft, int Archived, int UnreadEnquiries);

public record ActivityDto(int Id, string? AdminUserName, string Action, string EntityType, int? EntityId, string? Details, DateTime CreatedAt);

public record DashboardDto(DashboardCountsDto Counts, IReadOnlyList<VehicleSummaryDto> RecentListings, IReadOnlyList<ActivityDto> RecentActivity);
