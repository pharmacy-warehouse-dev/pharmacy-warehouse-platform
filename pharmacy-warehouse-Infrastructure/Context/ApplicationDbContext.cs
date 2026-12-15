using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using pharmacy_warehouse_Domain.Models;
using System.Security;

namespace pharmacy_warehouse_Infrastructure.Persistence;

public sealed class ApplicationDbContext
    : IdentityDbContext<User, AppRole, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Pharmacy> Pharmacies => Set<Pharmacy>();
    public DbSet<PharmacyMember> PharmacyMembers => Set<PharmacyMember>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<WarehouseServiceArea> WarehouseServiceAreas => Set<WarehouseServiceArea>();
    public DbSet<RefreshToken> RefreshTokens {get; set;}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasPostgresExtension("postgis");

        ConfigureUser(modelBuilder);
        ConfigureAdmin(modelBuilder);
        ConfigurePatient(modelBuilder);
        ConfigurePharmacy(modelBuilder);
        ConfigurePharmacyMember(modelBuilder);
        ConfigureWarehouse(modelBuilder);
        ConfigureWarehouseServiceArea(modelBuilder);
        ConfigurePermission(modelBuilder);
        ConfigureAppRole(modelBuilder);
        ConfigureRolePermission(modelBuilder);
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<User>();
        entity.ToTable("AspNetUsers", table =>
            table.HasCheckConstraint(
                "CK_AspNetUsers_AccountType",
                "\"AccountType\" IN (1, 2, 3, 4)"));

        entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Email).HasMaxLength(256).IsRequired(false);
        entity.Property(x => x.PhoneNumber).IsRequired().HasMaxLength(32);
        entity.Property(x => x.AccountType).HasConversion<int>().IsRequired();
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
        entity.Property(x => x.CreatedAt).IsRequired().HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(x => x.UpdatedAt).IsRequired(false);
    }

    private static void ConfigureAdmin(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Admin>();
        entity.ToTable("Admins", table =>
            table.HasCheckConstraint("CK_Admins_Role", "\"Role\" IN (1, 2, 3)"));

        entity.HasKey(x => x.UserId);
        entity.Property(x => x.UserId).ValueGeneratedNever();
        entity.Property(x => x.Role).HasConversion<int>().IsRequired();
        entity.HasOne(x => x.User)
            .WithOne(x => x.Admin)
            .HasForeignKey<Admin>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurePatient(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Patient>();
        entity.ToTable("Patients", table =>
        {
            table.HasCheckConstraint(
      "CK_Patients_RequiredText",
      "length(trim(\"Governorate\")) > 0 " +
      "AND length(trim(\"District\")) > 0 " +
      "AND length(trim(\"Street\")) > 0 " +
      "AND length(trim(\"Landmark\")) > 0");
            table.HasCheckConstraint(
                "CK_Patients_GpsLocation",
                "\"GpsLocation\" IS NULL OR (ST_SRID(\"GpsLocation\") = 4326 " +
                "AND ST_X(\"GpsLocation\") BETWEEN -180 AND 180 " +
                "AND ST_Y(\"GpsLocation\") BETWEEN -90 AND 90)");
        });

        entity.HasKey(x => x.UserId);
        entity.Property(x => x.UserId).ValueGeneratedNever();
        entity.Property(x => x.WhatsappPhone).HasMaxLength(32);
        entity.Property(x => x.Governorate).IsRequired().HasMaxLength(100);
        entity.Property(x => x.District).IsRequired().HasMaxLength(150);
        entity.Property(x => x.Street).IsRequired().HasMaxLength(300);
        entity.Property(x => x.Landmark).IsRequired().HasMaxLength(200);
        entity.Property(x => x.GpsLocation).HasColumnType("geometry(Point,4326)");
        entity.HasOne(x => x.User)
            .WithOne(x => x.Patient)
            .HasForeignKey<Patient>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurePharmacy(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Pharmacy>();
        entity.ToTable("Pharmacies", table =>
        {
            table.HasCheckConstraint(
                "CK_Pharmacies_ApprovalStatus",
                "\"ApprovalStatus\" IN (1, 2, 3)");
            table.HasCheckConstraint(
                "CK_Pharmacies_RequiredText",
                "length(trim(\"Name\")) > 0 AND length(trim(\"OwnerPhone\")) > 0 " +
                "AND length(trim(\"PurchasingManagerPhone\")) > 0 " +
                "AND length(trim(\"WhatsappNumber\")) > 0 " +
                "AND length(trim(\"Governorate\")) > 0 " +
                "AND length(trim(\"DistrictOrMarkaz\")) > 0 " +
                "AND length(trim(\"Street\")) > 0 AND length(trim(\"LicensePhoto\")) > 0");
            table.HasCheckConstraint(
                "CK_Pharmacies_LocationPin",
                "\"LocationPin\" IS NULL OR (ST_SRID(\"LocationPin\") = 4326 " +
                "AND ST_X(\"LocationPin\") BETWEEN -180 AND 180 " +
                "AND ST_Y(\"LocationPin\") BETWEEN -90 AND 90)");
        });

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
        entity.Property(x => x.OwnerPhone).IsRequired().HasMaxLength(32);
        entity.Property(x => x.PurchasingManagerPhone).IsRequired().HasMaxLength(32);
        entity.Property(x => x.WhatsappNumber).IsRequired().HasMaxLength(32);
        entity.Property(x => x.Governorate).IsRequired().HasMaxLength(100);
        entity.Property(x => x.DistrictOrMarkaz).IsRequired().HasMaxLength(150);
        entity.Property(x => x.Street).IsRequired().HasMaxLength(300);
        entity.Property(x => x.LocationPin).HasColumnType("geometry(Point,4326)");
        entity.Property(x => x.LicensePhoto).IsRequired().HasMaxLength(2048);
        entity.Property(x => x.ApprovalStatus).HasConversion<int>().IsRequired();
        entity.Property(x => x.RejectionReason).HasMaxLength(1000);
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(false);
        ConfigureAuditFields(entity);

        entity.HasOne(x => x.ReviewedByAdmin)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigurePharmacyMember(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PharmacyMember>();
        entity.ToTable("PharmacyMembers", table =>
            table.HasCheckConstraint(
                "CK_PharmacyMembers_MembershipRole",
                "\"MembershipRole\" IN (1, 2)"));

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.PharmacyId).IsRequired();
        entity.Property(x => x.UserId).IsRequired();
        entity.Property(x => x.MembershipRole).HasConversion<int>().IsRequired();
        entity.Property(x => x.BranchName).HasMaxLength(200);
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
        entity.HasIndex(x => x.UserId).IsUnique();

        entity.HasOne(x => x.Pharmacy)
            .WithMany(x => x.Members)
            .HasForeignKey(x => x.PharmacyId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.User)
            .WithOne(x => x.PharmacyMember)
            .HasForeignKey<PharmacyMember>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureWarehouse(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Warehouse>();
        entity.ToTable("Warehouses", table =>
        {
            table.HasCheckConstraint(
                "CK_Warehouses_CommissionPercentage",
                "\"CommissionPercentage\" >= 0 AND \"CommissionPercentage\" <= 100");
            table.HasCheckConstraint(
                "CK_Warehouses_MinOrderAmount",
                "\"MinOrderAmount\" >= 0");
            table.HasCheckConstraint(
                "CK_Warehouses_RequiredText",
                "length(trim(\"Name\")) > 0 AND length(trim(\"LicensePhoto\")) > 0 " +
                "AND length(trim(\"Governorate\")) > 0 AND length(trim(\"Address\")) > 0 " +
                " AND length(trim(\"OwnerPhone\")) > 0 " +
                "AND length(trim(\"ManagerPhone\")) > 0 ");
        });

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.UserId).IsRequired();
        entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
        entity.Property(x => x.LicensePhoto).IsRequired().HasMaxLength(2048);
        entity.Property(x => x.Governorate).IsRequired().HasMaxLength(100);
        entity.Property(x => x.Address).IsRequired().HasMaxLength(500);
        entity.Property(x => x.OwnerPhone).IsRequired().HasMaxLength(32);
        entity.Property(x => x.ManagerPhone).IsRequired().HasMaxLength(32);
         entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(false);
        entity.Property(x => x.SearchVisible).IsRequired().HasDefaultValue(true);
        entity.Property(x => x.CanReceiveOrders).IsRequired().HasDefaultValue(true);
        entity.Property(x => x.CreditPurchaseEnabled).IsRequired().HasDefaultValue(false);
        entity.Property(x => x.CommissionPercentage).HasPrecision(5, 2).IsRequired();
        entity.Property(x => x.MinOrderAmount).HasPrecision(18, 2).IsRequired();
        ConfigureAuditFields(entity);

        entity.HasIndex(x => x.UserId).IsUnique();
         entity.HasOne(x => x.User)
            .WithOne(x => x.Warehouse)
            .HasForeignKey<Warehouse>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureWarehouseServiceArea(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<WarehouseServiceArea>();
        entity.ToTable("WarehouseServiceAreas", table =>
            table.HasCheckConstraint(
                "CK_WarehouseServiceAreas_Polygon",
                "ST_SRID(\"Polygon\") = 4326 AND NOT ST_IsEmpty(\"Polygon\") AND ST_IsValid(\"Polygon\")"));

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.WarehouseId).IsRequired();
        entity.Property(x => x.Polygon).HasColumnType("geometry(Polygon,4326)").IsRequired();
        entity.Property(x => x.ApprovedAt).IsRequired(false);
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(false);
        ConfigureAuditFields(entity);

        entity.HasOne(x => x.Warehouse)
            .WithMany(x => x.ServiceAreas)
            .HasForeignKey(x => x.WarehouseId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.ApprovedByAdmin)
            .WithMany()
            .HasForeignKey(x => x.ApprovedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    private static void ConfigurePermission(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Permission>();
        entity.ToTable("Permissions", table =>
            table.HasCheckConstraint(
                "CK_Permissions_RequiredText",
                "length(trim(\"Code\")) > 0 AND length(trim(\"Name\")) > 0"));

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.Code).IsRequired().HasMaxLength(150);
        entity.Property(x => x.Name).IsRequired().HasMaxLength(200);
        entity.Property(x => x.Description).HasMaxLength(1000);
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
        ConfigureAuditFields(entity);
        entity.HasIndex(x => x.Code).IsUnique();
    }

    private static void ConfigureAppRole(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AppRole>();
        entity.ToTable("AspNetRoles");
        entity.Property(x => x.Description).HasMaxLength(1000);
        entity.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);
    }

    private static void ConfigureRolePermission(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<RolePermission>();
        entity.ToTable("RolePermissions");

        entity.HasKey(x => new { x.RoleId, x.PermissionId });
        entity.Property(x => x.RoleId).ValueGeneratedNever();
        entity.Property(x => x.PermissionId).ValueGeneratedNever();
        entity.Property(x => x.IsAllowed).IsRequired().HasDefaultValue(true);
        ConfigureAuditFields(entity);

        entity.HasOne(x => x.Role)
            .WithMany(x => x.RolePermissions)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(x => x.Permission)
            .WithMany(x => x.RolePermissions)
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureAuditFields<TEntity>(EntityTypeBuilder<TEntity> entity)
        where TEntity : BaseEntity
    {
        entity.Property(x => x.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(x => x.UpdatedAt).IsRequired(false);
    }
}
