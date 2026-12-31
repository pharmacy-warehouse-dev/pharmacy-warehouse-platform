using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetTopologySuite.Geometries;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Persistence;

public static class DatabaseSeeder
{
    private const string SeedReviewerEmail = "seed.reviewer@example.test";
    private const string SeedPatientEmail = "patient.test@example.com";
    private const string SeedWarehouseEmail = "warehouse1@example.com";

    private static readonly SeedAdmin[] DemoAdmins =
    [
        new("super.admin@example.test", "+201000000091", "Demo", "Super Admin", AdminRole.SuperAdmin),
        new("operations.admin@example.test", "+201000000092", "Demo", "Operations Admin", AdminRole.OperationsAdmin),
        new(SeedReviewerEmail, "+201000000099", "Seed", "Reviewer", AdminRole.SupportAdmin)
    ];

    private static readonly SeedPharmacy[] DemoPharmacies =
    [
        new(
            "pharma1@example.com",
            "+201000000001",
            "Nasr",
            "Nasr City Demo Pharmacy",
            "+201000000011",
            "+201000000021",
            "Cairo",
            "Nasr City",
            "Demo Street 1",
            "https://example.test/licenses/nasr-city.png",
            30.0626,
            31.3407),
        new(
            "pharma2@example.com",
            "+201000000002",
            "Dokki",
            "Dokki Demo Pharmacy",
            "+201000000012",
            "+201000000022",
            "Giza",
            "Dokki",
            "Demo Street 2",
            "https://example.test/licenses/dokki.png",
            30.0384,
            31.2123),
        new(
            "pharma3@example.com",
            "+201000000003",
            "Alexandria",
            "Alexandria Demo Pharmacy",
            "+201000000013",
            "+201000000023",
            "Alexandria",
            "Sidi Gaber",
            "Demo Street 3",
            "https://example.test/licenses/alexandria.png",
            31.2001,
            29.9187),
        new(
            "pharma4@example.com",
            "+201000000004",
            "Mansoura",
            "Mansoura Demo Pharmacy",
            "+201000000014",
            "+201000000024",
            "Dakahlia",
            "Mansoura",
            "Demo Street 4",
            "https://example.test/licenses/mansoura.png",
            31.0409,
            31.3785),
        new(
            "pharma5@example.com",
            "+201000000005",
            "Aswan",
            "Aswan Demo Pharmacy",
            "+201000000015",
            "+201000000025",
            "Aswan",
            "Aswan",
            "Demo Street 5",
            "https://example.test/licenses/aswan.png",
            24.0889,
            32.8998),
        new(
            "pharma6@example.com",
            "+201000000006",
            "Nasr",
            "Nasr City Demo Pharmacy 2",
            "+201000000016",
            "+201000000026",
            "Cairo",
            "Nasr City",
            "Demo Street 6",
            "https://example.test/licenses/nasr-city-2.png",
            30.0700,
            31.3300),
        new(
            "pharma7@example.com",
            "+201000000007",
            "Nasr",
            "Nasr City Demo Pharmacy 3",
            "+201000000017",
            "+201000000027",
            "Cairo",
            "Nasr City",
            "Demo Street 7",
            "https://example.test/licenses/nasr-city-3.png",
            30.0550,
            31.3500)
    ];

    public static async Task SeedAsync(
        IServiceProvider services,
        bool seedDemoPharmacies,
        string? demoPharmacyPassword,
        string? demoPatientPassword,
        string? demoAdminPassword = null,
        string? demoWarehousePassword = null)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<User>>();
        var dbContext = services.GetRequiredService<ApplicationDbContext>();

        await SeedRolesAsync(roleManager);

        if (!seedDemoPharmacies)
            return;

        if (string.IsNullOrWhiteSpace(demoAdminPassword))
        {
            services.GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(DatabaseSeeder))
                .LogWarning("Demo admin accounts were not seeded. Set SeedData:AdminPassword to a development-only password to enable them.");
        }
        else
        {
            await SeedDemoAdminsAsync(userManager, demoAdminPassword);
        }

        if (string.IsNullOrWhiteSpace(demoPharmacyPassword))
        {
            services.GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(DatabaseSeeder))
                .LogWarning(
                    "Demo pharmacies were not seeded. Set SeedData:PharmacyPassword to a development-only password to enable them.");
        }
        else
        {
            await SeedDemoPharmaciesAsync(userManager, dbContext, demoPharmacyPassword);
        }

        if (string.IsNullOrWhiteSpace(demoWarehousePassword))
        {
            services.GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(DatabaseSeeder))
                .LogWarning(
                    "Demo warehouse was not seeded. Set SeedData:WarehousePassword to a development-only password to enable it.");
        }
        else
        {
            await SeedDemoWarehouseAsync(userManager, dbContext, demoWarehousePassword);
        }

        if (string.IsNullOrWhiteSpace(demoPatientPassword))
        {
            services.GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(DatabaseSeeder))
                .LogWarning(
                    "Demo patient was not seeded. Set SeedData:PatientPassword to a development-only password to enable it.");
        }
        else
        {
            await SeedDemoPatientAsync(userManager, demoPatientPassword);
        }
    }
    /// <summary>
    /// Creates the first production SuperAdmin only when explicitly enabled.
    /// Set Bootstrap:Enabled=true and provide the Bootstrap credentials
    /// through deployment secrets. Disable it after successful bootstrap.
    /// </summary>
    public static async Task BootstrapFirstSuperAdminAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Bootstrap:Enabled"))
            return;

        var dbContext =
            services.GetRequiredService<ApplicationDbContext>();

        var userManager =
            services.GetRequiredService<UserManager<User>>();

        // Do not bootstrap another SuperAdmin if one already exists,
        // even if that account is currently inactive or rejected.
        var superAdminExists = await dbContext.Admins
            .AnyAsync(
                admin => admin.Role == AdminRole.SuperAdmin,
                cancellationToken);

        if (superAdminExists)
            return;

        var email = configuration["Bootstrap:Email"];
        var phoneNumber = configuration["Bootstrap:PhoneNumber"];
        var firstName = configuration["Bootstrap:FirstName"];
        var lastName = configuration["Bootstrap:LastName"];
        var password = configuration["Bootstrap:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(phoneNumber) ||
            string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Bootstrap SuperAdmin configuration is incomplete. " +
                "Configure Bootstrap:Email, PhoneNumber, FirstName, " +
                "LastName and Password.");
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Check again inside the transaction before creating the account.
        superAdminExists = await dbContext.Admins
            .AnyAsync(
                admin => admin.Role == AdminRole.SuperAdmin,
                cancellationToken);

        if (superAdminExists)
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        var admin = new Admin(
            email,
            phoneNumber,
            firstName,
            lastName,
            AdminRole.SuperAdmin);

        admin.ApproveRegistration();
        admin.Activate();

        var result = await userManager.CreateAsync(admin, password);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(error => error.Description));

            throw new InvalidOperationException(
                $"Failed to bootstrap the first SuperAdmin: {errors}");
        }

        await transaction.CommitAsync(cancellationToken);
    }
    private static async Task SeedDemoAdminsAsync(UserManager<User> userManager, string password)
    {
        foreach (var seed in DemoAdmins)
        {
            var existingUser = await userManager.FindByEmailAsync(seed.Email);
            if (existingUser is not null)
            {
                if (existingUser is not Admin existingAdmin)
                    throw new InvalidOperationException($"Cannot seed admin '{seed.Email}' because that email belongs to another account type.");

                if (existingAdmin.Role != seed.Role)
                    throw new InvalidOperationException($"Cannot seed admin '{seed.Email}' because it already has the '{existingAdmin.Role}' role instead of '{seed.Role}'.");

                var changed = false;
                if (existingAdmin.ApprovalStatus == ApprovalState.Rejected)
                {
                    existingAdmin.Resubmit(existingAdmin.Role);
                    changed = true;
                }
                if (existingAdmin.ApprovalStatus == ApprovalState.Pending)
                {
                    existingAdmin.ApproveRegistration();
                    changed = true;
                }
                else if (existingAdmin.ApprovalStatus != ApprovalState.Approved)
                {
                    throw new InvalidOperationException($"Cannot seed admin '{seed.Email}' because its account is not approved.");
                }

                if (!existingAdmin.IsActiveUser)
                {
                    existingAdmin.Activate();
                    changed = true;
                }

                if (changed)
                {
                    var updateResult = await userManager.UpdateAsync(existingAdmin);
                    EnsureSucceeded(updateResult, $"updating seeded admin '{seed.Email}'");
                }

                if (!await userManager.HasPasswordAsync(existingAdmin))
                {
                    var passwordResult = await userManager.AddPasswordAsync(existingAdmin, password);
                    EnsureSucceeded(passwordResult, $"setting a password for seeded admin '{seed.Email}'");
                }

                continue;
            }

            var admin = new Admin(seed.Email, seed.PhoneNumber, seed.FirstName, seed.LastName, seed.Role);
            admin.ApproveRegistration();
            admin.Activate();

            var createResult = await userManager.CreateAsync(admin, password);
            EnsureSucceeded(createResult, $"creating seeded admin '{seed.Email}'");
        }
    }

    private static async Task SeedDemoPharmaciesAsync(
        UserManager<User> userManager,
        ApplicationDbContext dbContext,
        string password)
    {
        var pharmaciesToCreate = new List<SeedPharmacy>();
        foreach (var seed in DemoPharmacies)
        {
            var existingUser = await userManager.FindByEmailAsync(seed.Email);
            if (existingUser is null)
            {
                pharmaciesToCreate.Add(seed);
                continue;
            }

            if (existingUser is not Pharmacy)
                throw new InvalidOperationException($"Cannot seed pharmacy '{seed.Email}' because that email belongs to another account type.");
        }

        if (pharmaciesToCreate.Count == 0)
            return;

        var reviewer = await dbContext.Admins
            .Where(admin => admin.IsActiveUser && admin.ApprovalStatus == ApprovalState.Approved)
            .OrderBy(admin => admin.CreatedAt)
            .FirstOrDefaultAsync();

        if (reviewer is null)
        {
            reviewer = new Admin(SeedReviewerEmail, "+201000000099", "Seed", "Reviewer", AdminRole.SupportAdmin);
            reviewer.ApproveRegistration();
            reviewer.Activate();

            var reviewerResult = await userManager.CreateAsync(reviewer);
            EnsureSucceeded(reviewerResult, $"creating seed reviewer '{SeedReviewerEmail}'");
        }

        foreach (var seed in pharmaciesToCreate)
        {
            var pharmacy = new Pharmacy(
                seed.Email,
                seed.PhoneNumber,
                "Demo",
                seed.LastName,
                seed.PharmacyName,
                seed.PhoneNumber,
                seed.PurchasingManagerPhone,
                seed.WhatsappPhone,
                seed.Governorate,
                seed.District,
                seed.Street,
                seed.LicensePhoto,
                seed.Latitude,
                seed.Longitude);

            pharmacy.Approve(reviewer.Id);

            var result = await userManager.CreateAsync(pharmacy, password);
            EnsureSucceeded(result, $"creating demo pharmacy '{seed.Email}'");
        }
    }
    // Development-only demo warehouse covering Nasr City, with items
    // and pricing, so the pharmacy search, cart, and order flow can
    // be tested right after startup. Idempotent: existing rows are
    // kept, missing rows are added, and the connection heartbeat is
    // refreshed on every startup. The heartbeat monitor marks the
    // warehouse offline after 150 seconds without a heartbeat, so
    // restart the API to bring the demo warehouse back online.
    private static async Task SeedDemoWarehouseAsync(
        UserManager<User> userManager,
        ApplicationDbContext dbContext,
        string password)
    {
        var existingUser = await userManager.FindByEmailAsync(SeedWarehouseEmail);
        Warehouse warehouse;
        if (existingUser is null)
        {
            var reviewer = await dbContext.Admins
                .Where(admin => admin.IsActiveUser && admin.ApprovalStatus == ApprovalState.Approved)
                .OrderBy(admin => admin.CreatedAt)
                .FirstOrDefaultAsync();

            if (reviewer is null)
            {
                reviewer = new Admin(SeedReviewerEmail, "+201000000099", "Seed", "Reviewer", AdminRole.SupportAdmin);
                reviewer.ApproveRegistration();
                reviewer.Activate();

                var reviewerResult = await userManager.CreateAsync(reviewer);
                EnsureSucceeded(reviewerResult, $"creating seed reviewer '{SeedReviewerEmail}'");
            }

            warehouse = Warehouse.CreateWarehouse(
                SeedWarehouseEmail,
                "+201000000051",
                "Demo",
                "Warehouse",
                "Nasr City Demo Warehouse",
                "https://example.test/licenses/demo-warehouse.png",
                "Cairo",
                "Demo Warehouse Street 1, Nasr City",
                "+201000000061",
                "+201000000071",
                reviewer.Id);
            warehouse.SetMinimumOrderAmount(500m);
            warehouse.SetCommissionPercentage(5m);
            warehouse.EnableCreditPurchase();

            var createResult = await userManager.CreateAsync(warehouse, password);
            EnsureSucceeded(createResult, $"creating demo warehouse '{SeedWarehouseEmail}'");
        }
        else if (existingUser is Warehouse existingWarehouse)
        {
            warehouse = existingWarehouse;
        }
        else
        {
            throw new InvalidOperationException(
                $"Cannot seed warehouse '{SeedWarehouseEmail}' because that email belongs to another account type.");
        }

        var reviewerId = warehouse.ReviewedByAdminId ?? warehouse.CreatedByAdminId ?? Guid.Empty;

        if (!await dbContext.WarehouseServiceAreas.AnyAsync(area => area.WarehouseId == warehouse.Id))
        {
            // Box around Nasr City covering the demo pharmacies there.
            var polygon = new Polygon(new LinearRing(
            [
                new Coordinate(31.20, 29.95),
                new Coordinate(31.50, 29.95),
                new Coordinate(31.50, 30.20),
                new Coordinate(31.20, 30.20),
                new Coordinate(31.20, 29.95)
            ]))
            {
                SRID = 4326
            };

            var serviceArea = new WarehouseServiceArea(Guid.NewGuid(), warehouse.Id, polygon);
            serviceArea.Approve(warehouse, reviewerId);
            dbContext.WarehouseServiceAreas.Add(serviceArea);
        }

        if (!await dbContext.WarehousePricings.AnyAsync(pricing => pricing.WarehouseId == warehouse.Id))
        {
            dbContext.WarehousePricings.Add(WarehousePricing.Create(
                warehouse.Id,
                cashTier: 10,
                credit15DiscountPercentage: 8m,
                credit30DiscountPercentage: 6m,
                credit45DiscountPercentage: 4m,
                credit60DiscountPercentage: 2m));
        }

        var demoItems = new (string Barcode, string NameAr, string NameEn, decimal Quantity, decimal ListPrice)[]
        {
            ("6221000000001", "بانادول اكسترا", "Panadol Extra", 500m, 100m),
            ("6221000000002", "اوجمنتين 1 جم", "Augmentin 1g", 300m, 200m),
            ("6221000000003", "كونكور 5 مجم", "Concor 5mg", 200m, 150m),
            ("6221000000004", "فيتامين سي", "Vitamin C", 1000m, 50m),
            ("6221000000005", "انسولين", "Insulin", 100m, 300m)
        };

        var existingBarcodes = await dbContext.WarehouseItems
            .Where(item => item.WarehouseId == warehouse.Id)
            .Select(item => item.Barcode)
            .ToListAsync();

        foreach (var demoItem in demoItems)
        {
            if (existingBarcodes.Contains(demoItem.Barcode))
                continue;

            dbContext.WarehouseItems.Add(WarehouseItem.CreateFromSync(
                warehouse.Id,
                demoItem.Barcode,
                demoItem.NameAr,
                demoItem.Quantity,
                demoItem.ListPrice,
                discountPercentage: 0m,
                nameEn: demoItem.NameEn,
                unitName: "Box",
                expiryDate: DateOnly.FromDateTime(DateTime.UtcNow.AddYears(2))));
        }

        var connection = await dbContext.WarehouseConnections
            .FirstOrDefaultAsync(item => item.WarehouseId == warehouse.Id);
        if (connection is null)
        {
            connection = new WarehouseConnection(warehouse.Id, ConnectionMode.ReadWrite, "seed");
            dbContext.WarehouseConnections.Add(connection);
        }
        connection.RecordHeartbeat(DateTimeOffset.UtcNow);
        connection.RecordSync(DateTimeOffset.UtcNow);

        await dbContext.SaveChangesAsync();
    }

    public static async Task SeedRolesOnlyAsync(IServiceProvider services)
    {
        var roleManager =
            services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        await SeedRolesAsync(roleManager);
    }
    private static async Task SeedDemoPatientAsync(UserManager<User> userManager, string password)
    {
        var existingUser = await userManager.FindByEmailAsync(SeedPatientEmail);
        if (existingUser is not null)
        {
            if (existingUser is not Patient)
                throw new InvalidOperationException($"Cannot seed patient '{SeedPatientEmail}' because that email belongs to another account type.");

            return;
        }

        var patient = new Patient(
            SeedPatientEmail,
            "+201011112222",
            "Test",
            "Patient",
            "Cairo",
            "Nasr City",
            "Demo Street",
            "Near the pharmacy",
            "+201011112222",
            30.0626,
            31.3407);

        var result = await userManager.CreateAsync(patient, password);
        EnsureSucceeded(result, $"creating demo patient '{SeedPatientEmail}'");
    }

    private static async Task SeedRolesAsync(
        RoleManager<IdentityRole<Guid>> roleManager)
    {
        var roleNames = Enum.GetNames<AdminRole>()
            .Concat(Enum.GetNames<MemberRole>())
            .Append(UserType.Patient.ToString())
            .Distinct(StringComparer.Ordinal);

        foreach (var roleName in roleNames)
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            EnsureSucceeded(result, $"creating role '{roleName}'");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Failed while {operation}: {errors}");
        }
    }

    private sealed record SeedAdmin(string Email, string PhoneNumber, string FirstName, string LastName, AdminRole Role);

    private sealed record SeedPharmacy(
        string Email,
        string PhoneNumber,
        string LastName,
        string PharmacyName,
        string PurchasingManagerPhone,
        string WhatsappPhone,
        string Governorate,
        string District,
        string Street,
        string LicensePhoto,
        double Latitude,
        double Longitude);
}
