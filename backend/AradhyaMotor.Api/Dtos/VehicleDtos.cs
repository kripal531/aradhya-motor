using System.ComponentModel.DataAnnotations;
using AradhyaMotor.Api.Domain;

namespace AradhyaMotor.Api.Dtos;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public record ImageDto(int Id, string Url, bool IsCover, int DisplayOrder, string? OriginalFileName = null);

/// <summary>Card shown in public and admin lists.</summary>
public record VehicleSummaryDto(
    int Id, string ListingCode, string Slug, string Title, VehicleType VehicleType,
    string? Make, string? Model, int? ModelYear, decimal Price, bool IsNegotiable,
    int? KilometresDriven, FuelType? FuelType, ListingStatus Status, bool IsFeatured,
    string? CoverImageUrl, DateTime? PublishedAt, DateTime CreatedAt, bool IsArchived);

/// <summary>Public detail page. Contains no private admin data.</summary>
public record VehicleDetailDto(
    int Id, string ListingCode, string Slug, string Title, VehicleType VehicleType,
    string? Make, string? Model, string? Variant, int? ModelYear, int? RegistrationYear,
    decimal Price, bool IsNegotiable, int? KilometresDriven, FuelType? FuelType,
    TransmissionType? Transmission, int? OwnerCount, VehicleCondition? Condition,
    string? Colour, string? RegistrationLocation, string? Description,
    ListingStatus Status, DateTime? PublishedAt, IReadOnlyList<ImageDto> Images);

/// <summary>Admin view: every field, including internal notes and audit info.</summary>
public record AdminVehicleDto(
    int Id, string ListingCode, string Slug, string Title, VehicleType VehicleType,
    string? Make, string? Model, string? Variant, int? ModelYear, int? RegistrationYear,
    decimal Price, bool IsNegotiable, int? KilometresDriven, FuelType? FuelType,
    TransmissionType? Transmission, int? OwnerCount, VehicleCondition? Condition,
    string? Colour, string? RegistrationLocation, string? Description, string? InternalNotes,
    ListingStatus Status, bool IsFeatured, bool IsArchived,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? PublishedAt, DateTime? SoldAt, DateTime? ArchivedAt,
    string? CreatedBy, string? UpdatedBy, IReadOnlyList<ImageDto> Images);

public class VehicleUpsertRequest : IValidatableObject
{
    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = "";

    [Required]
    public VehicleType? VehicleType { get; set; }

    [StringLength(60)] public string? Make { get; set; }
    [StringLength(60)] public string? Model { get; set; }
    [StringLength(60)] public string? Variant { get; set; }

    [Range(1950, 2100)] public int? ModelYear { get; set; }
    [Range(1950, 2100)] public int? RegistrationYear { get; set; }

    [Required, Range(typeof(decimal), "0", "100000000", ErrorMessage = "Price must be between â‚¹0 and â‚¹10,00,00,000.")]
    public decimal? Price { get; set; }

    public bool IsNegotiable { get; set; }

    [Range(0, 5_000_000)] public int? KilometresDriven { get; set; }
    public FuelType? FuelType { get; set; }
    public TransmissionType? Transmission { get; set; }
    [Range(0, 20)] public int? OwnerCount { get; set; }
    public VehicleCondition? Condition { get; set; }

    [StringLength(40)] public string? Colour { get; set; }
    [StringLength(100)] public string? RegistrationLocation { get; set; }
    [StringLength(5000)] public string? Description { get; set; }
    [StringLength(5000)] public string? InternalNotes { get; set; }

    public bool IsFeatured { get; set; }

    /// <summary>Only Draft or Available are accepted on create (Save as Draft / Publish).</summary>
    public ListingStatus? Status { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var maxYear = DateTime.UtcNow.Year + 1;
        if (ModelYear > maxYear)
            yield return new ValidationResult($"Model year cannot be after {maxYear}.", [nameof(ModelYear)]);
        if (RegistrationYear > maxYear)
            yield return new ValidationResult($"Registration year cannot be after {maxYear}.", [nameof(RegistrationYear)]);
        if (ModelYear.HasValue && RegistrationYear.HasValue && RegistrationYear < ModelYear)
            yield return new ValidationResult("Registration year cannot be before model year.", [nameof(RegistrationYear)]);
    }
}

public class StatusChangeRequest
{
    [Required] public ListingStatus? Status { get; set; }
    [StringLength(500)] public string? Notes { get; set; }
}

public class ReorderImagesRequest
{
    [Required, MinLength(1)] public List<int> ImageIds { get; set; } = new();
}

public record StatusHistoryDto(int Id, ListingStatus? OldStatus, ListingStatus NewStatus, string? ChangedBy, DateTime ChangedAt, string? Notes);

public class PublicVehicleQuery
{
    public string? Q { get; set; }
    public VehicleType? VehicleType { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? Make { get; set; }
    public string? Model { get; set; }
    public int? MinYear { get; set; }
    public int? MaxYear { get; set; }
    public FuelType? FuelType { get; set; }
    public TransmissionType? Transmission { get; set; }
    public VehicleCondition? Condition { get; set; }
    /// <summary>"sold" shows the sold archive (only if enabled in settings).</summary>
    public string? View { get; set; }
    /// <summary>newest | price_asc | price_desc</summary>
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public class AdminVehicleQuery
{
    public string? Q { get; set; }
    public ListingStatus? Status { get; set; }
    public VehicleType? VehicleType { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    /// <summary>active (default) | archived | all</summary>
    public string? Scope { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public record VehicleFilterOptionsDto(IReadOnlyList<string> Makes, IReadOnlyList<string> Models, int? MinYear, int? MaxYear);

