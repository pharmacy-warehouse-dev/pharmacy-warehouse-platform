using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Persistence;

public sealed class ApplicationDbContext
    : IdentityDbContext<User, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Pharmacy> Pharmacies => Set<Pharmacy>();
    public DbSet<PharmacyBranch> PharmacyBranches => Set<PharmacyBranch>();
    public DbSet<PharmacyEmployee> PharmacyEmployees => Set<PharmacyEmployee>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<WarehouseServiceArea> WarehouseServiceAreas => Set<WarehouseServiceArea>();
    public DbSet<RefreshToken> RefreshTokens {get; set;}

    public DbSet<WarehouseConnection> WarehouseConnections =>
        Set<WarehouseConnection>();

    public DbSet<ConnectionEvent> ConnectionEvents =>
        Set<ConnectionEvent>();

    public DbSet<Notification> Notifications =>
        Set<Notification>();
    public DbSet<UserDeviceToken> UserDeviceTokens =>
    Set<UserDeviceToken>();
    public DbSet<PrescriptionRequest> PrescriptionRequests =>
     Set<PrescriptionRequest>();

    public DbSet<PrescriptionResponse> PrescriptionResponses =>
        Set<PrescriptionResponse>();

    public DbSet<PrescriptionResponseItem> PrescriptionResponseItems =>
        Set<PrescriptionResponseItem>();

    public DbSet<PrescriptionRequestRecipient> PrescriptionRequestRecipients =>
        Set<PrescriptionRequestRecipient>();

    public DbSet<PrescriptionImageCleanupJob> PrescriptionImageCleanupJobs =>
        Set<PrescriptionImageCleanupJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasPostgresExtension("postgis");

        ConfigureUser(modelBuilder);
        ConfigureAdmin(modelBuilder);
        ConfigureAdminAuditLog(modelBuilder);
        ConfigurePatient(modelBuilder);
        ConfigurePharmacy(modelBuilder);
        ConfigurePharmacyBranch(modelBuilder);
        ConfigurePharmacyEmployee(modelBuilder);
        ConfigureWarehouse(modelBuilder);
        ConfigureWarehouseServiceArea(modelBuilder);
        ConfigureWarehouseConnection(modelBuilder);
        ConfigureConnectionEvent(modelBuilder);
        ConfigureNotification(modelBuilder);
        ConfigureUserDeviceToken(modelBuilder);
        ConfigurePrescriptionRequests(modelBuilder);
        ConfigurePrescriptionImageCleanupJobs(modelBuilder);
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<User>();

        // User and all derived entities use TPH because they inherit from IdentityUser<Guid>.
        entity.ToTable("AspNetUsers", table =>
            {
            table.HasCheckConstraint("CK_AspNetUsers_AccountType", "\"AccountType\" IN (1, 2, 3, 4)");
            table.HasCheckConstraint("CK_AspNetUsers_ApprovalStatus", "\"ApprovalStatus\" IN (1, 2, 3)");
            table.HasCheckConstraint("CK_AspNetUsers_AdminRole", "\"Role\" IN (1, 2, 3)");
                table.HasCheckConstraint(
          "CK_AspNetUsers_PatientRequiredFields",
          "\"UserType\" <> 'Patient' OR (" +
          "\"Patient_WhatsappPhone\" IS NOT NULL AND length(trim(\"Patient_WhatsappPhone\")) > 0 " +
          "AND \"Patient_Governorate\" IS NOT NULL AND length(trim(\"Patient_Governorate\")) > 0 " +
          "AND \"District\" IS NOT NULL AND length(trim(\"District\")) > 0 " +
          "AND \"Patient_Street\" IS NOT NULL AND length(trim(\"Patient_Street\")) > 0 " +
          "AND \"Landmark\" IS NOT NULL AND length(trim(\"Landmark\")) > 0 " +
          "AND \"GpsLocation\" IS NOT NULL " +
          "AND ST_SRID(\"GpsLocation\") = 4326 " +
          "AND ST_X(\"GpsLocation\") BETWEEN -180 AND 180 " +
          "AND ST_Y(\"GpsLocation\") BETWEEN -90 AND 90)");

                table.HasCheckConstraint(
                    "CK_AspNetUsers_PharmacyRequiredFields",
                    "\"UserType\" <> 'Pharmacy' OR (" +
                    "\"Name\" IS NOT NULL AND length(trim(\"Name\")) > 0 " +
                    "AND \"OwnerPhone\" IS NOT NULL AND length(trim(\"OwnerPhone\")) > 0 " +
                    "AND \"PurchasingManagerPhone\" IS NOT NULL AND length(trim(\"PurchasingManagerPhone\")) > 0 " +
                    "AND \"WhatsappPhone\" IS NOT NULL AND length(trim(\"WhatsappPhone\")) > 0 " +
                    "AND \"Governorate\" IS NOT NULL AND length(trim(\"Governorate\")) > 0 " +
                    "AND \"DistrictOrMarkaz\" IS NOT NULL AND length(trim(\"DistrictOrMarkaz\")) > 0 " +
                    "AND \"Street\" IS NOT NULL AND length(trim(\"Street\")) > 0 " +
                    "AND \"LicensePhoto\" IS NOT NULL AND length(trim(\"LicensePhoto\")) > 0 " +
                    "AND \"LocationPin\" IS NOT NULL " +
                    "AND ST_SRID(\"LocationPin\") = 4326 " +
                    "AND ST_X(\"LocationPin\") BETWEEN -180 AND 180 " +
                    "AND ST_Y(\"LocationPin\") BETWEEN -90 AND 90)");

                table.HasCheckConstraint(
                    "CK_AspNetUsers_PharmacyEmployeeRequiredFields",
                    "\"UserType\" <> 'PharmacyEmployee' OR (" +
                    "\"ParentPharmacyId\" IS NOT NULL AND \"ParentPharmacyId\" <> '00000000-0000-0000-0000-000000000000' " +
                    "AND \"BranchId\" IS NOT NULL AND \"BranchId\" <> '00000000-0000-0000-0000-000000000000')");

                table.HasCheckConstraint(
                    "CK_AspNetUsers_WarehouseCommissionPercentage",
                    "\"CommissionPercentage\" BETWEEN 0 AND 100");

                table.HasCheckConstraint(
                    "CK_AspNetUsers_WarehouseMinOrderAmount",
                    "\"MinOrderAmount\" >= 0");
            }

            );
        entity.HasDiscriminator<string>("UserType")
            .HasValue<User>("User")
            .HasValue<Patient>("Patient")
            .HasValue<Pharmacy>("Pharmacy")
            .HasValue<PharmacyEmployee>("PharmacyEmployee")
            .HasValue<Warehouse>("Warehouse")
            .HasValue<Admin>("Admin");

        entity.Property(x => x.Id).ValueGeneratedOnAdd();
        entity.Property(x => x.PublicId).ValueGeneratedOnAdd();
        entity.HasIndex(x => x.PublicId).IsUnique();

        entity.Property(x => x.UserName).HasMaxLength(256).IsRequired();
        entity.Property(x => x.NormalizedUserName).HasMaxLength(256);
        entity.HasIndex(x => x.NormalizedUserName)
            .IsUnique()
            .HasDatabaseName("UserNameIndex");
        entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
        entity.Property(x => x.NormalizedEmail).HasMaxLength(256);
        entity.HasIndex(x => x.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("EmailIndex");
        entity.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
        entity.HasIndex(x => x.PhoneNumber)
            .IsUnique()
            .HasDatabaseName("IX_AspNetUsers_PhoneNumber");
        entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        entity.Property(x => x.AccountType).HasConversion<int>().IsRequired();
        entity.Property(x => x.ApprovalStatus).HasConversion<int>().IsRequired();
        entity.Property(x => x.IsActiveUser).IsRequired().HasDefaultValue(true);
        entity.Property(x => x.CreatedAt).IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(x => x.UpdatedAt).IsRequired(false);
        entity.Property(x => x.ReviewedAt).IsRequired(false);
       // entity.HasCheckConstraint("CK_AspNetUsers_AccountType", "\"AccountType\" IN (1, 2, 3, 4)");
    }

    private static void ConfigureAdmin(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Admin>();
        entity.Property(x => x.Role).HasConversion<int>().IsRequired();
        entity.Property(x => x.ReviewedByAdminId).IsRequired(false);
        entity.Property(x => x.RejectionReason).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.DeactivationReason).HasMaxLength(1000).IsRequired(false);
        entity.HasIndex(x => x.ReviewedByAdminId);
        entity.HasOne(x => x.ReviewedByAdmin)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);
       // entity.HasCheckConstraint("CK_AspNetUsers_AdminRole", "\"Role\" IN (1, 2, 3)");
    }

    private static void ConfigureAdminAuditLog(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AdminAuditLog>();
        entity.ToTable("AdminAuditLogs");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.ActorAdminId).IsRequired();
        entity.Property(x => x.Action).HasMaxLength(100).IsRequired();
        entity.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
        entity.Property(x => x.EntityId).IsRequired();
        entity.Property(x => x.BeforeStatus).HasMaxLength(100).IsRequired(false);
        entity.Property(x => x.AfterStatus).HasMaxLength(100).IsRequired(false);
        entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.IpAddress).HasMaxLength(45).IsRequired(false);
        entity.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        entity.HasIndex(x => x.CreatedAt);
        entity.HasIndex(x => new { x.ActorAdminId, x.CreatedAt });
        entity.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAt });
        entity.HasIndex(x => new { x.Action, x.CreatedAt });
        entity.HasOne<Admin>()
            .WithMany()
            .HasForeignKey(x => x.ActorAdminId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurePatient(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Patient>();
        entity.Property(x => x.WhatsappPhone).HasMaxLength(32).IsRequired(false);
        entity.Property(x => x.Governorate).HasMaxLength(100).IsRequired(false);
        entity.Property(x => x.District).HasMaxLength(150).IsRequired(false);
        entity.Property(x => x.Street).HasMaxLength(300).IsRequired(false);
        entity.Property(x => x.Landmark).HasMaxLength(200).IsRequired(false);
        entity.Property(x => x.GpsLocation).HasColumnType("geometry(Point,4326)").IsRequired(false);
       
    }

    private static void ConfigurePharmacy(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Pharmacy>();
        entity.Property(x => x.Name).HasMaxLength(200).IsRequired(false);
        entity.Property(x => x.OwnerPhone).HasMaxLength(32).IsRequired(false);
        entity.Property(x => x.PurchasingManagerPhone).HasMaxLength(32).IsRequired(false);
        entity.Property(x => x.WhatsappPhone).HasMaxLength(32).IsRequired(false);
        entity.Property(x => x.Governorate).HasMaxLength(100).IsRequired(false);
        entity.Property(x => x.DistrictOrMarkaz).HasMaxLength(150).IsRequired(false);
        entity.Property(x => x.Street).HasMaxLength(300).IsRequired(false);
        entity.Property(x => x.LocationPin).HasColumnType("geometry(Point,4326)").IsRequired(false);
        entity.Property(x => x.LicensePhoto).HasMaxLength(2048).IsRequired(false);
        entity.Property(x => x.RejectionReason).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.DeactivationReason).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(false);

        entity.HasOne(x => x.ReviewedByAdmin)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);
 
    }

    private static void ConfigurePharmacyBranch(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PharmacyBranch>();
        entity.ToTable("PharmacyBranches", table =>
        {
            table.HasCheckConstraint("CK_PharmacyBranches_ApprovalStatus", "\"ApprovalStatus\" IN (1, 2, 3)");
            table.HasCheckConstraint(
                "CK_PharmacyBranches_LocationPin",
                "ST_SRID(\"LocationPin\") = 4326 AND ST_X(\"LocationPin\") BETWEEN -180 AND 180 AND ST_Y(\"LocationPin\") BETWEEN -90 AND 90");
        });

        entity.HasKey(branch => branch.Id);
        entity.Property(branch => branch.Id).ValueGeneratedNever();
        entity.Property(branch => branch.Name).HasMaxLength(200).IsRequired();
        entity.Property(branch => branch.OwnerPhone).HasMaxLength(32).IsRequired();
        entity.Property(branch => branch.PurchasingManagerPhone).HasMaxLength(32).IsRequired();
        entity.Property(branch => branch.WhatsappPhone).HasMaxLength(32).IsRequired();
        entity.Property(branch => branch.Governorate).HasMaxLength(100).IsRequired();
        entity.Property(branch => branch.DistrictOrMarkaz).HasMaxLength(150).IsRequired();
        entity.Property(branch => branch.Street).HasMaxLength(300).IsRequired();
        entity.Property(branch => branch.LocationPin).HasColumnType("geometry(Point,4326)").IsRequired();
        entity.Property(branch => branch.LicensePhoto).HasMaxLength(2048).IsRequired();
        entity.Property(branch => branch.ApprovalStatus).HasConversion<int>().IsRequired();
        entity.Property(branch => branch.IsActive).IsRequired().HasDefaultValue(false);
        entity.Property(branch => branch.RejectionReason).HasMaxLength(1000).IsRequired(false);
        entity.Property(branch => branch.DeactivationReason).HasMaxLength(1000).IsRequired(false);

        entity.HasIndex(branch => branch.ParentPharmacyId);
        entity.HasIndex(branch => branch.ReviewedByAdminId);
        entity.HasOne(branch => branch.ParentPharmacy)
            .WithMany(pharmacy => pharmacy.BranchLocations)
            .HasForeignKey(branch => branch.ParentPharmacyId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(branch => branch.ReviewedByAdmin)
            .WithMany()
            .HasForeignKey(branch => branch.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigurePharmacyEmployee(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PharmacyEmployee>();
        entity.Property(employee => employee.ParentPharmacyId);
        entity.Property(employee => employee.BranchId);
        entity.Property(employee => employee.DeactivationReason).HasMaxLength(1000).IsRequired(false);
        entity.HasIndex(employee => employee.ParentPharmacyId);
        entity.HasIndex(employee => employee.BranchId);
        entity.HasOne(employee => employee.ParentPharmacy)
            .WithMany()
            .HasForeignKey(employee => employee.ParentPharmacyId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(employee => employee.Branch)
            .WithMany()
            .HasForeignKey(employee => employee.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureWarehouse(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Warehouse>();
        entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
        entity.Property(x => x.LicensePhoto).HasMaxLength(2048).IsRequired();
        entity.Property(x => x.Governorate).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Address).HasMaxLength(500).IsRequired();
        entity.Property(x => x.OwnerPhone).HasMaxLength(32).IsRequired();
        entity.Property(x => x.WhatsappPhone).HasMaxLength(32).IsRequired();
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(false);
        entity.Property(x => x.SearchVisible).IsRequired().HasDefaultValue(true);
        entity.Property(x => x.CanReceiveOrders).IsRequired().HasDefaultValue(true);
        entity.Property(x => x.CreditPurchaseEnabled).IsRequired().HasDefaultValue(false);
        entity.Property(x => x.CommissionPercentage).HasPrecision(5, 2).IsRequired();
        entity.Property(x => x.MinOrderAmount).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.ReviewedByAdminId).IsRequired(false);
        entity.Property(x => x.RejectionReason).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.DeactivationReason).HasMaxLength(1000).IsRequired(false);
        entity.HasIndex(x => x.ReviewedByAdminId);
        entity.HasOne(x => x.ReviewedByAdmin)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);
        entity.Property(x => x.CreatedByAdminId).IsRequired(false);
        entity.HasIndex(x => x.CreatedByAdminId);
        entity.HasOne(x => x.CreatedByAdmin)
            .WithMany()
            .HasForeignKey(x => x.CreatedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);

    }

    private static void ConfigureWarehouseServiceArea(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<WarehouseServiceArea>();
        entity.ToTable("WarehouseServiceAreas", table =>
        {
            table.HasCheckConstraint(
          "CK_WarehouseServiceAreas_Polygon",
          "ST_SRID(\"Polygon\") = 4326 AND NOT ST_IsEmpty(\"Polygon\") AND ST_IsValid(\"Polygon\")");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.WarehouseId).IsRequired();
        entity.Property(x => x.Polygon).HasColumnType("geometry(Polygon,4326)").IsRequired();
        entity.Property(x => x.ReviewedAt).IsRequired(false);
        entity.Property(x => x.ReviewedByAdminId).HasColumnName("ReviewedByAdmin").IsRequired(false);
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(false);
        entity.Property(x => x.CreatedAt).IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(x => x.UpdatedAt).IsRequired(false);
        entity.HasIndex(x => x.WarehouseId);

        entity.HasOne(x => x.Warehouse)
            .WithMany(x => x.ServiceAreas)
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.ReviewedByAdmin)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);
      
    }
    private static void ConfigureWarehouseConnection(
      ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<WarehouseConnection>();

        entity.ToTable("WarehouseConnections");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.WarehouseId).IsRequired();

        entity.Property(x => x.Mode)
            .HasConversion<int>()
            .IsRequired();

        entity.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        entity.Property(x => x.AgentVersion)
            .HasMaxLength(255)
            .IsRequired();

        entity.Property(x => x.LastHeartbeatAt).IsRequired(false);
        entity.Property(x => x.LastSyncAt).IsRequired(false);

        entity.HasIndex(x => x.WarehouseId).IsUnique();

        entity.HasIndex(x => new
        {
            x.Status,
            x.LastHeartbeatAt
        });

        entity.Property<uint>("xmin").IsRowVersion();

        entity.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureConnectionEvent(
        ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ConnectionEvent>();

        entity.ToTable("ConnectionEvents");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.WarehouseConnectionId).IsRequired();

        entity.Property(x => x.EventType)
            .HasConversion<int>()
            .IsRequired();

        entity.Property(x => x.OccurredAt).IsRequired();
        entity.Property(x => x.Details).HasMaxLength(2000).IsRequired();

        entity.HasIndex(x => new
        {
            x.WarehouseConnectionId,
            x.OccurredAt
        });

        entity.HasOne(x => x.WarehouseConnection)
            .WithMany(x => x.Events)
            .HasForeignKey(x => x.WarehouseConnectionId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureNotification(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Notification>();

        entity.ToTable("Notifications");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.UserId).IsRequired();

        entity.Property(x => x.Type)
            .HasConversion<int>()
            .IsRequired();
        entity.Property(x => x.ReadAt)
    .IsRequired(false);
        entity.Property(x => x.Message).HasMaxLength(4000).IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.SentAt).IsRequired(false);
        entity.Property(x => x.AttemptCount).IsRequired().HasDefaultValue(0);
        entity.Property(x => x.NextAttemptAt).IsRequired();
        entity.Property(x => x.LastAttemptAt).IsRequired(false);
        entity.Property(x => x.LastError).HasMaxLength(2000).IsRequired(false);
        entity.Property(x => x.ProcessingUntil).IsRequired(false);

       
        entity.HasIndex(x => new
        {
            x.UserId,
            x.CreatedAt,
        });

        entity.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
    private static void ConfigureUserDeviceToken(
    ModelBuilder modelBuilder)
    {
        var entity =
            modelBuilder.Entity<UserDeviceToken>();

        entity.ToTable("UserDeviceTokens");

        entity.HasKey(x => x.Id);

        entity.Property(x => x.Id)
            .ValueGeneratedNever();

        entity.Property(x => x.UserId)
            .IsRequired();

        entity.Property(x => x.Token)
            .HasMaxLength(4096)
            .IsRequired();

        entity.Property(x => x.Platform)
            .HasConversion<int>()
            .IsRequired();

        entity.Property(x => x.CreatedAt)
            .IsRequired();

        entity.Property(x => x.LastUsedAt)
            .IsRequired();

        entity.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        entity.HasIndex(x => x.Token)
            .IsUnique();

        entity.HasIndex(x => new
        {
            x.UserId,
            x.IsActive,
            x.Platform
        });

        entity.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
    private static void ConfigurePrescriptionRequests(
        ModelBuilder modelBuilder)
    {
        var request = modelBuilder.Entity<PrescriptionRequest>();

        request.ToTable("PrescriptionRequests");
        request.HasKey(x => x.Id);

        request.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        request.Property(x => x.PrescriptionImagePath)
            .HasMaxLength(2048)
            .IsRequired(false);

        request.Property(x => x.WrittenNote)
            .HasMaxLength(4000)
            .IsRequired(false);

        request.Property(x => x.PatientName).HasMaxLength(201).IsRequired();
        request.Property(x => x.PatientPhoneNumber).HasMaxLength(32).IsRequired();
        request.Property(x => x.PatientGovernorate).HasMaxLength(100).IsRequired();
        request.Property(x => x.PatientDistrict).HasMaxLength(150).IsRequired();
        request.Property(x => x.PatientStreet).HasMaxLength(300).IsRequired();
        request.Property(x => x.PatientLandmark).HasMaxLength(200).IsRequired();
        request.Property(x => x.PatientLatitude).IsRequired();
        request.Property(x => x.PatientLongitude).IsRequired();

        request.Property(x => x.CreatedAt).IsRequired();
        request.Property(x => x.UpdatedAt).IsRequired(false);
        request.Property(x => x.ExpiredAt).IsRequired(false);
        request.Property(x => x.CompletedAt).IsRequired(false);
        request.Property(x => x.CancelledAt).IsRequired(false);
        request.Property<uint>("xmin").IsRowVersion();
        request.HasIndex(x => new
        {
            x.PatientId,
            x.Status,
            x.CreatedAt
        });
        request.HasIndex(x => new { x.Status, x.CreatedAt });

        request.HasOne(x => x.Patient)
            .WithMany()
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        var recipient = modelBuilder.Entity<PrescriptionRequestRecipient>();
        recipient.ToTable("PrescriptionRequestRecipients");
        recipient.HasKey(x => x.Id);
        recipient.Property(x => x.DeliveredAt).IsRequired();
        recipient.Property(x => x.SeenAt).IsRequired(false);
        recipient.HasIndex(x => new { x.PrescriptionRequestId, x.PharmacyId }).IsUnique();
        recipient.HasIndex(x => new { x.PharmacyId, x.DeliveredAt });
        recipient.HasOne(x => x.PrescriptionRequest)
            .WithMany(x => x.Recipients)
            .HasForeignKey(x => x.PrescriptionRequestId)
            .OnDelete(DeleteBehavior.Cascade);
        recipient.HasOne(x => x.Pharmacy)
            .WithMany()
            .HasForeignKey(x => x.PharmacyId)
            .OnDelete(DeleteBehavior.Restrict);

        var response = modelBuilder.Entity<PrescriptionResponse>();

        response.ToTable("PrescriptionResponses");
        response.HasKey(x => x.Id);

        response.Property(x => x.AvailabilityStatus)
            .HasConversion<int>()
            .IsRequired();

        response.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        response.Property(x => x.Details)
            .HasMaxLength(4000)
            .IsRequired(false);

        response.Property(x => x.CreatedAt).IsRequired();
        response.Property(x => x.UpdatedAt).IsRequired(false);

        response.HasOne(x => x.PrescriptionRequest)
            .WithMany(x => x.Responses)
            .HasForeignKey(x => x.PrescriptionRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        response.HasOne(x => x.Pharmacy)
            .WithMany()
            .HasForeignKey(x => x.PharmacyId)
            .OnDelete(DeleteBehavior.Restrict);

        response.HasIndex(x => new { x.PrescriptionRequestId, x.PharmacyId }).IsUnique();

        var item = modelBuilder.Entity<PrescriptionResponseItem>();

        item.ToTable("PrescriptionResponseItems");
        item.HasKey(x => x.Id);
        item.Property(x => x.MedicineName).HasMaxLength(300).IsRequired();
        item.Property(x => x.Quantity).IsRequired();
        item.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired(false);
        item.Property(x => x.IsAvailable).IsRequired();

        item.HasOne(x => x.PrescriptionResponse)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.PrescriptionResponseId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurePrescriptionImageCleanupJobs(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PrescriptionImageCleanupJob>();

        entity.ToTable("PrescriptionImageCleanupJobs");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.StorageKey).HasMaxLength(2048).IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.CompletedAt).IsRequired(false);
        entity.Property(x => x.AttemptCount).HasDefaultValue(0).IsRequired();
        entity.Property(x => x.NextAttemptAt).IsRequired();
        entity.Property(x => x.LastAttemptAt).IsRequired(false);
        entity.Property(x => x.ProcessingUntil).IsRequired(false);
        entity.Property(x => x.LastError).HasMaxLength(2000).IsRequired(false);
        entity.HasIndex(x => new { x.CompletedAt, x.NextAttemptAt });
        entity.Property<uint>("xmin").IsRowVersion();
    }

}
