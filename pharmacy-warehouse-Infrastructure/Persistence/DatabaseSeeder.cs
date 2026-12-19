using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Persistence;

public static class DatabaseSeeder
{
    private const string SeedReviewerEmail = "seed.reviewer@example.test";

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
            31.2123)
    ];

    public static async Task SeedAsync(
        IServiceProvider services,
        bool seedDemoPharmacies,
        string? demoPharmacyPassword)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<User>>();
        var dbContext = services.GetRequiredService<ApplicationDbContext>();

        await SeedRolesAsync(roleManager);

        if (!seedDemoPharmacies)
            return;

        if (string.IsNullOrWhiteSpace(demoPharmacyPassword))
        {
            services.GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(DatabaseSeeder))
                .LogWarning(
                    "Demo pharmacies were not seeded. Set SeedData:PharmacyPassword to a development-only password to enable them.");
            return;
        }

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
            {
                throw new InvalidOperationException(
                    $"Cannot seed pharmacy '{seed.Email}' because that email belongs to another account type.");
            }
        }

        if (pharmaciesToCreate.Count == 0)
            return;

        var reviewer = await dbContext.Admins
            .Where(admin => admin.IsActiveUser && admin.ApprovalStatus == ApprovalState.Approved)
            .OrderBy(admin => admin.CreatedAt)
            .FirstOrDefaultAsync();

        if (reviewer is null)
        {
            reviewer = new Admin(
                SeedReviewerEmail,
                "+201000000099",
                "Seed",
                "Reviewer",
                AdminRole.SupportAdmin);
            reviewer.ApproveRegistration();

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

            var result = await userManager.CreateAsync(pharmacy, demoPharmacyPassword);
            EnsureSucceeded(result, $"creating demo pharmacy '{seed.Email}'");
        }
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
