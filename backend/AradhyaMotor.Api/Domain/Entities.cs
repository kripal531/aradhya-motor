namespace AradhyaMotor.Api.Domain;

public class AdminUser
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Admin;
    public bool IsActive { get; set; } = true;
    /// <summary>Changes whenever the password changes; invalidates existing login cookies.</summary>
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class VehicleListing
{
    public int Id { get; set; }
    public string ListingCode { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public VehicleType VehicleType { get; set; }
    public string? Make { get; set; }
    public string? Model { get; set; }
    public string? Variant { get; set; }
    public int? ModelYear { get; set; }
    public int? RegistrationYear { get; set; }
    public decimal Price { get; set; }
    public bool IsNegotiable { get; set; }
    public int? KilometresDriven { get; set; }
    public FuelType? FuelType { get; set; }
    public TransmissionType? Transmission { get; set; }
    public int? OwnerCount { get; set; }
    public VehicleCondition? Condition { get; set; }
    public string? Colour { get; set; }
    public string? RegistrationLocation { get; set; }
    public string? Description { get; set; }
    /// <summary>Private notes for the owner. Never returned by public endpoints.</summary>
    public string? InternalNotes { get; set; }
    public ListingStatus Status { get; set; } = ListingStatus.Draft;
    public bool IsFeatured { get; set; }
    public bool IsArchived { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime? SoldAt { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public int? CreatedByAdminId { get; set; }
    public int? UpdatedByAdminId { get; set; }

    public AdminUser? CreatedByAdmin { get; set; }
    public AdminUser? UpdatedByAdmin { get; set; }
    public List<VehicleImage> Images { get; set; } = new();
    public List<ListingStatusHistory> StatusHistory { get; set; } = new();
}

public class VehicleImage
{
    public int Id { get; set; }
    public int VehicleListingId { get; set; }
    /// <summary>Path relative to the uploads root, e.g. "vehicles/12/abc.jpg".</summary>
    public string StoragePath { get; set; } = "";
    /// <summary>Public URL, e.g. "/uploads/vehicles/12/abc.jpg".</summary>
    public string ImageUrl { get; set; } = "";
    public string OriginalFileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long FileSize { get; set; }
    public bool IsCover { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; }

    public VehicleListing? VehicleListing { get; set; }
}

public class Enquiry
{
    public int Id { get; set; }
    public int? VehicleListingId { get; set; }
    public string CustomerName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public EnquiryStatus Status { get; set; } = EnquiryStatus.New;

    public VehicleListing? VehicleListing { get; set; }
}

public class BusinessSettings
{
    public int Id { get; set; }
    public string BusinessName { get; set; } = "";
    public string OwnerName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string WhatsAppNumber { get; set; } = "";
    public string? Email { get; set; }
    public string Address { get; set; } = "";
    public string OpeningHours { get; set; } = "";
    public string? MapUrl { get; set; }
    public string HeroTitle { get; set; } = "";
    public string HeroSubtitle { get; set; } = "";
    public string AboutText { get; set; } = "";
    public string PrivacyContent { get; set; } = "";
    public string TermsContent { get; set; } = "";
    public bool ShowReservedPublicly { get; set; } = true;
    public bool ShowSoldArchive { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ListingStatusHistory
{
    public int Id { get; set; }
    public int VehicleListingId { get; set; }
    public ListingStatus? OldStatus { get; set; }
    public ListingStatus NewStatus { get; set; }
    public int? ChangedByAdminId { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Notes { get; set; }

    public VehicleListing? VehicleListing { get; set; }
    public AdminUser? ChangedByAdmin { get; set; }
}

public class ActivityLog
{
    public int Id { get; set; }
    public int? AdminUserId { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }

    public AdminUser? AdminUser { get; set; }
}
