namespace AradhyaMotor.Api.Domain;

// Enums are stored as text in PostgreSQL so rows stay readable in pgAdmin.

public enum ListingStatus
{
    Draft,
    Available,
    Reserved,
    Sold
}

public enum VehicleType
{
    Auto,
    ThreeWheeler,
    Other
}

public enum FuelType
{
    Petrol,
    Diesel,
    CNG,
    LPG,
    Electric,
    Other
}

public enum TransmissionType
{
    Manual,
    Automatic
}

public enum VehicleCondition
{
    Excellent,
    Good,
    Fair,
    NeedsWork
}

public enum EnquiryStatus
{
    New,
    Contacted,
    Closed
}

public static class Roles
{
    public const string Admin = "Admin";
}
