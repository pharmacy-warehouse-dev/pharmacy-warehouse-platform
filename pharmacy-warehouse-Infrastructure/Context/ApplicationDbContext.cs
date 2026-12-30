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
    public DbSet<Drug> Drugs => Set<Drug>();
    public DbSet<ActiveIngredient> ActiveIngredients => Set<ActiveIngredient>();

    public DbSet<DrugActiveIngredient> DrugActiveIngredients =>
        Set<DrugActiveIngredient>();

    public DbSet<WarehouseItem> WarehouseItems => Set<WarehouseItem>();
    public DbSet<SyncLog> SyncLogs => Set<SyncLog>();
    public DbSet<WarehousePricing> WarehousePricings => Set<WarehousePricing>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<ReturnRequestItem> ReturnRequestItems => Set<ReturnRequestItem>();
    public DbSet<WarehouseRating> WarehouseRatings => Set<WarehouseRating>();
    public DbSet<CommissionRecord> CommissionRecords => Set<CommissionRecord>();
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
        ConfigureDrug(modelBuilder);
        ConfigureActiveIngredient(modelBuilder);
        ConfigureDrugActiveIngredient(modelBuilder);
        ConfigureWarehouseItem(modelBuilder);
        ConfigureSyncLog(modelBuilder);
        ConfigureWarehousePricing(modelBuilder);
        ConfigureCart(modelBuilder);
        ConfigureCartItem(modelBuilder);
        ConfigureOrder(modelBuilder);
        ConfigureOrderItem(modelBuilder);
        ConfigureOrderStatusHistory(modelBuilder);
        ConfigureSupportTicket(modelBuilder);
        ConfigureSupportMessage(modelBuilder);
        ConfigureReturnRequest(modelBuilder);
        ConfigureReturnRequestItem(modelBuilder);
        ConfigureWarehouseRating(modelBuilder);
        ConfigureCommissionRecord(modelBuilder);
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
        entity.Property(x => x.CreditEligible).IsRequired().HasDefaultValue(false);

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
        entity.Property(x => x.SearchVisible).IsRequired().HasDefaultValue(false);
        entity.Property(x => x.CanReceiveOrders).IsRequired().HasDefaultValue(false);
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
        entity.Property(x => x.RejectionReason).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.CreatedAt).IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(x => x.UpdatedAt).IsRequired(false);
        entity.HasIndex(x => x.WarehouseId);
        // One active service area per warehouse.
        entity.HasIndex(x => x.WarehouseId)
            .IsUnique()
            .HasFilter("\"IsActive\" = true")
            .HasDatabaseName("IX_WarehouseServiceAreas_WarehouseId_Active");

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

    private static void ConfigureDrug(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Drug>();

        entity.ToTable("Drugs");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.NameAr).HasMaxLength(300).IsRequired();
        entity.Property(x => x.NameEn).HasMaxLength(300).IsRequired(false);
        entity.Property(x => x.Description).HasMaxLength(4000).IsRequired(false);
        entity.Property(x => x.NormalizedNameAr).HasMaxLength(300).IsRequired();
        entity.Property(x => x.NormalizedNameEn).HasMaxLength(300).IsRequired();
        // Optional for platform drugs; unique when present.
        entity.Property(x => x.Barcode).HasMaxLength(64).IsRequired(false);
         entity.Property(x => x.ExpiryDate).IsRequired(false);
        entity.Property(x => x.Price).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.DiscountPercentage).HasPrecision(5, 2).IsRequired();
        entity.Property(x => x.IsActive).IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired(false);

        entity.HasIndex(x => x.NormalizedNameAr);
        entity.HasIndex(x => x.NormalizedNameEn);
        entity.HasIndex(x => x.Barcode)
            .IsUnique()
            .HasFilter("\"Barcode\" IS NOT NULL");
    }

    private static void ConfigureActiveIngredient(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ActiveIngredient>();

        entity.ToTable("ActiveIngredients");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.Name).HasMaxLength(300).IsRequired();
        entity.Property(x => x.NormalizedName).HasMaxLength(300).IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired(false);

        entity.HasIndex(x => x.NormalizedName).IsUnique();
    }

    private static void ConfigureDrugActiveIngredient(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<DrugActiveIngredient>();

        entity.ToTable("DrugActiveIngredients");
        entity.HasKey(x => new { x.DrugId, x.ActiveIngredientId });
        entity.Property(x => x.Note).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.CreatedAt).IsRequired();

        entity.HasOne(x => x.Drug)
            .WithMany(x => x.DrugActiveIngredients)
            .HasForeignKey(x => x.DrugId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.ActiveIngredient)
            .WithMany(x => x.DrugActiveIngredients)
            .HasForeignKey(x => x.ActiveIngredientId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureWarehouseItem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<WarehouseItem>();

        entity.ToTable("WarehouseItems");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.WarehouseId).IsRequired();
        entity.Property(x => x.NameAr).HasMaxLength(300).IsRequired();
        entity.Property(x => x.NameEn).HasMaxLength(300).IsRequired(false);
        entity.Property(x => x.NormalizedNameAr).HasMaxLength(300).IsRequired();
        entity.Property(x => x.NormalizedNameEn).HasMaxLength(300).IsRequired();
        entity.Property(x => x.Description).HasMaxLength(4000).IsRequired(false);

        // The barcode belongs to the warehouse and is the item's
        // identity inside it, so it is required and unique per warehouse.
        entity.Property(x => x.Barcode).HasMaxLength(64).IsRequired();
        entity.Property(x => x.UnitName).HasMaxLength(64).IsRequired(false);
        entity.Property(x => x.QuantityOnHand).HasPrecision(18, 3).IsRequired();
        entity.Property(x => x.ExpiryDate).IsRequired(false);
        entity.Property(x => x.ListPrice).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.DiscountPercentage).HasPrecision(5, 2).IsRequired();
        entity.Property(x => x.Status).HasConversion<int>().IsRequired();
        entity.Property(x => x.LastSyncLogId).IsRequired(false);
        entity.Property(x => x.LastSyncedAt).IsRequired(false);
        entity.Property(x => x.SourceUpdatedAt).IsRequired(false);
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired(false);

        entity.HasIndex(x => new { x.WarehouseId, x.Barcode }).IsUnique();
        entity.HasIndex(x => x.NormalizedNameAr);
        entity.HasIndex(x => x.NormalizedNameEn);
        entity.HasIndex(x => x.ExpiryDate);

        entity.HasOne(x => x.Warehouse)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.LastSyncLog)
            .WithMany()
            .HasForeignKey(x => x.LastSyncLogId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigureSyncLog(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SyncLog>();

        entity.ToTable("SyncLogs");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.WarehouseId).IsRequired();
        entity.Property(x => x.WarehouseConnectionId).IsRequired(false);
        entity.Property(x => x.Direction).HasConversion<int>().IsRequired();
        entity.Property(x => x.Trigger).HasConversion<int>().IsRequired();
        entity.Property(x => x.Mode).HasConversion<int>().IsRequired();
        entity.Property(x => x.Status).HasConversion<int>().IsRequired();
        entity.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        entity.Property(x => x.AgentVersion).HasMaxLength(64).IsRequired();
        entity.Property(x => x.SchemaMappingVersion).HasMaxLength(64).IsRequired(false);
        entity.Property(x => x.ExternalReference).HasMaxLength(128).IsRequired(false);
        entity.Property(x => x.RetryOfSyncLogId).IsRequired(false);
        entity.Property(x => x.AttemptNumber).IsRequired();
        entity.Property(x => x.ReceivedCount).IsRequired();
        entity.Property(x => x.CreatedCount).IsRequired();
        entity.Property(x => x.UpdatedCount).IsRequired();
        entity.Property(x => x.DeletedCount).IsRequired();
        entity.Property(x => x.SkippedCount).IsRequired();
        entity.Property(x => x.FailedCount).IsRequired();
        entity.Property(x => x.IsFullSync).IsRequired();
        entity.Property(x => x.SourceCursorBefore).HasMaxLength(512).IsRequired(false);
        entity.Property(x => x.SourceCursorAfter).HasMaxLength(512).IsRequired(false);
        entity.Property(x => x.ErrorMessage).HasMaxLength(2000).IsRequired(false);
        entity.Property(x => x.StartedAt).IsRequired();
        entity.Property(x => x.CompletedAt).IsRequired(false);
        entity.Property(x => x.CreatedAt).IsRequired();

        // Computed in the domain, never stored.
        entity.Ignore(x => x.ProcessedCount);
        entity.Ignore(x => x.Duration);
        entity.Ignore(x => x.IsFinished);

        entity.HasIndex(x => new { x.WarehouseId, x.IdempotencyKey }).IsUnique();
        entity.HasIndex(x => new { x.WarehouseId, x.Direction, x.StartedAt });

        entity.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.WarehouseConnection)
            .WithMany()
            .HasForeignKey(x => x.WarehouseConnectionId)
            .OnDelete(DeleteBehavior.SetNull);

        entity.HasOne(x => x.RetryOfSyncLog)
            .WithMany()
            .HasForeignKey(x => x.RetryOfSyncLogId)
            .OnDelete(DeleteBehavior.Restrict);
    }
    private static void ConfigureWarehousePricing(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<WarehousePricing>();

        entity.ToTable("WarehousePricings", table =>
            table.HasCheckConstraint(
                "CK_WarehousePricings_CashTier",
                "\"CashTier\" BETWEEN 1 AND 12"));
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.WarehouseId).IsRequired();
        entity.Property(x => x.CashTier).IsRequired();
        entity.Property(x => x.Credit15DiscountPercentage).HasPrecision(5, 2);
        entity.Property(x => x.Credit30DiscountPercentage).HasPrecision(5, 2);
        entity.Property(x => x.Credit45DiscountPercentage).HasPrecision(5, 2);
        entity.Property(x => x.Credit60DiscountPercentage).HasPrecision(5, 2);
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired(false);
        entity.Ignore(x => x.CashDiscountPercentage);

        // One pricing row per warehouse.
        entity.HasIndex(x => x.WarehouseId).IsUnique();

        entity.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureCart(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Cart>();

        entity.ToTable("Carts", table =>
            table.HasCheckConstraint(
                "CK_Carts_PaymentTerm",
                "\"PaymentTerm\" IN (1, 2, 3, 4, 5)"));
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.PharmacyId).IsRequired();
        entity.Property(x => x.BranchId).IsRequired(false);
        entity.Property(x => x.PaymentTerm).HasConversion<int>().IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired();

        // One cart per owner: the pharmacy itself (no branch) and
        // each branch. A plain unique index on (PharmacyId, BranchId)
        // would not stop duplicate pharmacy carts, because Postgres
        // treats NULL branch ids as distinct.
        entity.HasIndex(x => x.PharmacyId)
            .IsUnique()
            .HasFilter("\"BranchId\" IS NULL")
            .HasDatabaseName("IX_Carts_PharmacyId_NoBranch");
        entity.HasIndex(x => x.BranchId)
            .IsUnique()
            .HasFilter("\"BranchId\" IS NOT NULL")
            .HasDatabaseName("IX_Carts_BranchId");

        entity.HasOne(x => x.Pharmacy)
            .WithMany()
            .HasForeignKey(x => x.PharmacyId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureCartItem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CartItem>();

        entity.ToTable("CartItems", table =>
            table.HasCheckConstraint(
                "CK_CartItems_Quantity",
                "\"Quantity\" > 0"));
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.CartId).IsRequired();
        entity.Property(x => x.WarehouseItemId).IsRequired();
        entity.Property(x => x.Quantity).IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired();

        // The same warehouse item appears once per cart; adding it
        // again increases the quantity of the existing row.
        entity.HasIndex(x => new { x.CartId, x.WarehouseItemId }).IsUnique();
        entity.HasIndex(x => x.WarehouseItemId);

        entity.HasOne(x => x.Cart)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.CartId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.WarehouseItem)
            .WithMany()
            .HasForeignKey(x => x.WarehouseItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureOrder(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>("OrderNumberSequence")
            .StartsAt(1)
            .IncrementsBy(1);

        var entity = modelBuilder.Entity<Order>();

        entity.ToTable("Orders", table =>
        {
            table.HasCheckConstraint("CK_Orders_Status", "\"Status\" IN (1, 2, 3, 4, 5, 6, 7)");
            table.HasCheckConstraint("CK_Orders_PaymentTerm", "\"PaymentTerm\" IN (1, 2, 3, 4, 5)");
            table.HasCheckConstraint("CK_Orders_Totals", "\"Subtotal\" >= 0 AND \"DiscountTotal\" >= 0 AND \"Total\" >= 0");
            table.HasCheckConstraint("CK_Orders_MinOrderAmountSnapshot", "\"MinOrderAmountSnapshot\" >= 0");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.Sequence)
            .HasDefaultValueSql("nextval('\"OrderNumberSequence\"')")
            .ValueGeneratedOnAdd();
        entity.Ignore(x => x.OrderNumber);
        entity.Property(x => x.PharmacyId).IsRequired();
        entity.Property(x => x.BranchId).IsRequired(false);
        entity.Property(x => x.WarehouseId).IsRequired();
        entity.Property(x => x.Status).HasConversion<int>().IsRequired();
        entity.Property(x => x.PaymentTerm).HasConversion<int>().IsRequired();
        entity.Property(x => x.Subtotal).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.DiscountTotal).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.Total).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.MinOrderAmountSnapshot).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.HasPendingModification).IsRequired();
        entity.Property(x => x.RejectionReason).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.PlacedAt).IsRequired();
        entity.Property(x => x.AcceptedAt).IsRequired(false);
        entity.Property(x => x.CompletedAt).IsRequired(false);
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired();

        entity.HasIndex(x => x.Sequence).IsUnique();
        entity.HasIndex(x => new { x.PharmacyId, x.CreatedAt });
        entity.HasIndex(x => new { x.WarehouseId, x.Status });
        entity.HasIndex(x => x.BranchId);
        entity.HasIndex(x => x.Status);

        entity.HasOne(x => x.Pharmacy)
            .WithMany()
            .HasForeignKey(x => x.PharmacyId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Warehouse)
            .WithMany()
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureOrderItem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<OrderItem>();

        entity.ToTable("OrderItems", table =>
        {
            table.HasCheckConstraint("CK_OrderItems_Quantity", "\"Quantity\" > 0");
            table.HasCheckConstraint("CK_OrderItems_ProposedQuantity", "\"ProposedQuantity\" IS NULL OR \"ProposedQuantity\" > 0");
            table.HasCheckConstraint("CK_OrderItems_Prices", "\"ListUnitPrice\" >= 0 AND \"NetUnitPrice\" >= 0 AND \"LineTotal\" >= 0");
            table.HasCheckConstraint("CK_OrderItems_DiscountPercentage", "\"DiscountPercentage\" >= 0 AND \"DiscountPercentage\" <= 100");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.OrderId).IsRequired();
        entity.Property(x => x.WarehouseItemId).IsRequired();
        entity.Property(x => x.BarcodeSnapshot).HasMaxLength(64).IsRequired();
        entity.Property(x => x.NameArSnapshot).HasMaxLength(300).IsRequired();
        entity.Property(x => x.NameEnSnapshot).HasMaxLength(300).IsRequired(false);
        entity.Property(x => x.Quantity).IsRequired();
        entity.Property(x => x.ProposedQuantity).IsRequired(false);
        entity.Property(x => x.ListUnitPrice).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.DiscountPercentage).HasPrecision(5, 2).IsRequired();
        entity.Property(x => x.NetUnitPrice).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.LineTotal).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.CreatedAt).IsRequired();
        entity.Property(x => x.UpdatedAt).IsRequired();

        entity.HasIndex(x => new { x.OrderId, x.WarehouseItemId }).IsUnique();
        entity.HasIndex(x => x.WarehouseItemId);

        entity.HasOne(x => x.Order)
            .WithMany(x => x.Items)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.WarehouseItem)
            .WithMany()
            .HasForeignKey(x => x.WarehouseItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureOrderStatusHistory(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<OrderStatusHistory>();

        entity.ToTable("OrderStatusHistories", table =>
        {
            table.HasCheckConstraint("CK_OrderStatusHistories_FromStatus", "\"FromStatus\" IS NULL OR \"FromStatus\" IN (1, 2, 3, 4, 5, 6, 7)");
            table.HasCheckConstraint("CK_OrderStatusHistories_ToStatus", "\"ToStatus\" IN (1, 2, 3, 4, 5, 6, 7)");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.OrderId).IsRequired();
        entity.Property(x => x.FromStatus).HasConversion<int>().IsRequired(false);
        entity.Property(x => x.ToStatus).HasConversion<int>().IsRequired();
        entity.Property(x => x.ChangedByUserId).IsRequired();
        entity.Property(x => x.Note).HasMaxLength(1000).IsRequired(false);
        entity.Property(x => x.CreatedAt).IsRequired();

        entity.HasIndex(x => new { x.OrderId, x.CreatedAt });

        entity.HasOne(x => x.Order)
            .WithMany()
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureSupportTicket(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SupportTicket>();

        entity.ToTable("SupportTickets", table =>
        {
            table.HasCheckConstraint("CK_SupportTickets_Type", "\"Type\" IN (1, 2, 3, 4)");
            table.HasCheckConstraint("CK_SupportTickets_Status", "\"Status\" IN (1, 2, 3, 4)");
            table.HasCheckConstraint("CK_SupportTickets_OrderRequired",
                "\"Type\" NOT IN (2, 3) OR \"OrderId\" IS NOT NULL");
        });

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Subject).HasMaxLength(200).IsRequired();
        entity.HasOne(x => x.OpenedByUser).WithMany()
            .HasForeignKey(x => x.OpenedByUserId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Order).WithMany()
            .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(x => new { x.OpenedByUserId, x.CreatedAt });
        entity.HasIndex(x => new { x.Status, x.CreatedAt });
        entity.HasIndex(x => x.OrderId);
        // One open cancellation ticket per order.
        entity.HasIndex(x => x.OrderId)
            .HasDatabaseName("IX_SupportTickets_OrderId_OpenCancellation")
            .IsUnique()
            .HasFilter("\"Type\" = 3 AND \"Status\" IN (1, 2)");
    }

    private static void ConfigureSupportMessage(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<SupportMessage>();

        entity.ToTable("SupportMessages");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Body).HasMaxLength(4000).IsRequired();
        entity.HasOne(x => x.Ticket).WithMany(x => x.Messages)
            .HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.SenderUser).WithMany()
            .HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
        entity.HasIndex(x => new { x.TicketId, x.CreatedAt });
    }

    private static void ConfigureReturnRequest(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ReturnRequest>();
        entity.ToTable("ReturnRequests", table =>
        {
            table.HasCheckConstraint("CK_ReturnRequests_Status", "\"Status\" IN (1, 2, 3, 4)");
            table.HasCheckConstraint("CK_ReturnRequests_TotalAmount", "\"TotalAmount\" >= 0");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        entity.Property(x => x.Status).HasConversion<int>().IsRequired();
        entity.Property(x => x.TotalAmount).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.RejectionReason).HasMaxLength(1000).IsRequired(false);
        entity.HasIndex(x => new { x.PharmacyId, x.CreatedAt });
        entity.HasIndex(x => new { x.WarehouseId, x.Status });
        entity.HasIndex(x => x.OrderId);
        entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Pharmacy).WithMany().HasForeignKey(x => x.PharmacyId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureReturnRequestItem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ReturnRequestItem>();
        entity.ToTable("ReturnRequestItems", table =>
        {
            table.HasCheckConstraint("CK_ReturnRequestItems_Quantity", "\"Quantity\" > 0");
            table.HasCheckConstraint("CK_ReturnRequestItems_Prices", "\"UnitPrice\" >= 0 AND \"LineTotal\" >= 0");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.LineTotal).HasPrecision(18, 2).IsRequired();
        entity.HasIndex(x => new { x.ReturnRequestId, x.OrderItemId }).IsUnique();
        entity.HasOne(x => x.ReturnRequest).WithMany(x => x.Items)
            .HasForeignKey(x => x.ReturnRequestId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.OrderItem).WithMany()
            .HasForeignKey(x => x.OrderItemId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureWarehouseRating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<WarehouseRating>();
        entity.ToTable("WarehouseRatings", table =>
        {
            table.HasCheckConstraint("CK_WarehouseRatings_Stars",
                "\"DeliverySpeed\" BETWEEN 1 AND 5 AND \"QuantityAccuracy\" BETWEEN 1 AND 5 AND \"Price\" BETWEEN 1 AND 5");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.Comment).HasMaxLength(1000).IsRequired(false);
        entity.Ignore(x => x.AverageRating);
        entity.HasIndex(x => x.OrderId).IsUnique();
        entity.HasIndex(x => new { x.WarehouseId, x.CreatedAt });
        entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Pharmacy).WithMany().HasForeignKey(x => x.PharmacyId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureCommissionRecord(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CommissionRecord>();
        entity.ToTable("CommissionRecords", table =>
        {
            table.HasCheckConstraint("CK_CommissionRecords_Status", "\"Status\" IN (1, 2)");
            table.HasCheckConstraint("CK_CommissionRecords_Amounts",
                "\"OrderAmount\" >= 0 AND \"DiscountAmount\" >= 0 AND \"ReturnAmount\" >= 0 AND \"NetAmount\" >= 0 AND \"CommissionAmount\" >= 0");
            table.HasCheckConstraint("CK_CommissionRecords_Rate",
                "\"CommissionRateSnapshot\" >= 0 AND \"CommissionRateSnapshot\" <= 100");
        });
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.OrderAmount).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.DiscountAmount).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.ReturnAmount).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.NetAmount).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.CommissionRateSnapshot).HasPrecision(5, 2).IsRequired();
        entity.Property(x => x.CommissionAmount).HasPrecision(18, 2).IsRequired();
        entity.Property(x => x.Status).HasConversion<int>().IsRequired();
        entity.HasIndex(x => x.OrderId).IsUnique();
        entity.HasIndex(x => new { x.WarehouseId, x.CreatedAt });
        entity.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        entity.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
    }
}
