using AradhyaMotor.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace AradhyaMotor.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<VehicleListing> VehicleListings => Set<VehicleListing>();
    public DbSet<VehicleImage> VehicleImages => Set<VehicleImage>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<BusinessSettings> BusinessSettings => Set<BusinessSettings>();
    public DbSet<ListingStatusHistory> ListingStatusHistory => Set<ListingStatusHistory>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        // Store every enum as readable text.
        b.Properties<ListingStatus>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<VehicleType>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<FuelType>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<TransmissionType>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<VehicleCondition>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<EnquiryStatus>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<AdminUser>(e =>
        {
            e.ToTable("AdminUsers");
            e.Property(x => x.UserName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            e.Property(x => x.Role).HasMaxLength(30).IsRequired();
            e.Property(x => x.SecurityStamp).HasMaxLength(64).IsRequired();
            e.HasIndex(x => x.UserName).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
        });

        m.Entity<VehicleListing>(e =>
        {
            e.ToTable("VehicleListings", t =>
            {
                t.HasCheckConstraint("CK_VehicleListings_Price_NonNegative", "\"Price\" >= 0");
                t.HasCheckConstraint("CK_VehicleListings_Km_NonNegative", "\"KilometresDriven\" IS NULL OR \"KilometresDriven\" >= 0");
                t.HasCheckConstraint("CK_VehicleListings_OwnerCount_Range", "\"OwnerCount\" IS NULL OR (\"OwnerCount\" >= 0 AND \"OwnerCount\" <= 20)");
                t.HasCheckConstraint("CK_VehicleListings_ModelYear_Range", "\"ModelYear\" IS NULL OR (\"ModelYear\" >= 1950 AND \"ModelYear\" <= 2100)");
                t.HasCheckConstraint("CK_VehicleListings_RegYear_Range", "\"RegistrationYear\" IS NULL OR (\"RegistrationYear\" >= 1950 AND \"RegistrationYear\" <= 2100)");
            });
            e.Property(x => x.ListingCode).HasMaxLength(20).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(220).IsRequired();
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.Make).HasMaxLength(60);
            e.Property(x => x.Model).HasMaxLength(60);
            e.Property(x => x.Variant).HasMaxLength(60);
            e.Property(x => x.Price).HasPrecision(12, 2);
            e.Property(x => x.Colour).HasMaxLength(40);
            e.Property(x => x.RegistrationLocation).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(5000);
            e.Property(x => x.InternalNotes).HasMaxLength(5000);

            e.HasIndex(x => x.ListingCode).IsUnique();
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.VehicleType);
            e.HasIndex(x => x.Price);
            e.HasIndex(x => x.ModelYear);
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => new { x.IsDeleted, x.IsArchived, x.Status });

            e.HasOne(x => x.CreatedByAdmin).WithMany().HasForeignKey(x => x.CreatedByAdminId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.UpdatedByAdmin).WithMany().HasForeignKey(x => x.UpdatedByAdminId).OnDelete(DeleteBehavior.SetNull);
        });

        m.Entity<VehicleImage>(e =>
        {
            e.ToTable("VehicleImages");
            e.Property(x => x.StoragePath).HasMaxLength(300).IsRequired();
            e.Property(x => x.ImageUrl).HasMaxLength(400).IsRequired();
            e.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(50).IsRequired();
            e.HasOne(x => x.VehicleListing).WithMany(v => v.Images)
                .HasForeignKey(x => x.VehicleListingId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.VehicleListingId, x.DisplayOrder });
        });

        m.Entity<Enquiry>(e =>
        {
            e.ToTable("Enquiries");
            e.Property(x => x.CustomerName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(20).IsRequired();
            e.Property(x => x.Message).HasMaxLength(2000).IsRequired();
            e.HasOne(x => x.VehicleListing).WithMany()
                .HasForeignKey(x => x.VehicleListingId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.VehicleListingId);
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.IsRead);
        });

        m.Entity<BusinessSettings>(e =>
        {
            e.ToTable("BusinessSettings");
            e.Property(x => x.BusinessName).HasMaxLength(100).IsRequired();
            e.Property(x => x.OwnerName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(20).IsRequired();
            e.Property(x => x.WhatsAppNumber).HasMaxLength(20).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Address).HasMaxLength(300).IsRequired();
            e.Property(x => x.OpeningHours).HasMaxLength(300).IsRequired();
            e.Property(x => x.MapUrl).HasMaxLength(500);
            e.Property(x => x.HeroTitle).HasMaxLength(150).IsRequired();
            e.Property(x => x.HeroSubtitle).HasMaxLength(300).IsRequired();
            e.Property(x => x.AboutText).HasMaxLength(5000).IsRequired();
            e.Property(x => x.PrivacyContent).HasMaxLength(10000).IsRequired();
            e.Property(x => x.TermsContent).HasMaxLength(10000).IsRequired();
        });

        m.Entity<ListingStatusHistory>(e =>
        {
            e.ToTable("ListingStatusHistory");
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasOne(x => x.VehicleListing).WithMany(v => v.StatusHistory)
                .HasForeignKey(x => x.VehicleListingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ChangedByAdmin).WithMany()
                .HasForeignKey(x => x.ChangedByAdminId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.VehicleListingId);
            e.HasIndex(x => x.ChangedAt);
        });

        m.Entity<ActivityLog>(e =>
        {
            e.ToTable("ActivityLogs");
            e.Property(x => x.Action).HasMaxLength(60).IsRequired();
            e.Property(x => x.EntityType).HasMaxLength(60).IsRequired();
            e.Property(x => x.Details).HasMaxLength(1000);
            e.HasOne(x => x.AdminUser).WithMany()
                .HasForeignKey(x => x.AdminUserId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.AdminUserId);
        });
    }
}
