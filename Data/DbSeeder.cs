using EcoLink.Constants;
using EcoLink.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EcoLink.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(
            AppDbContext context,
            RoleManager<IdentityRole<int>> roleManager,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            bool isDevelopment)

        {
            await SeedMaterialTypesAsync(context);
            foreach (var role in AppRoles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole<int>(role));
            }

            var adminEmail = configuration["Seed:AdminEmail"]
                ?? throw new InvalidOperationException("Seed:AdminEmail is missing from configuration.");
            var adminPassword = configuration["Seed:AdminPassword"]
                ?? throw new InvalidOperationException("Seed:AdminPassword is missing from configuration.");

            await CreateUserIfMissingAsync(userManager, adminEmail, "System Admin", adminPassword, AppRoles.Admin);

            if (isDevelopment)
            {
                await SeedDevelopmentDataAsync(context, userManager);
            }
        }


        private static readonly string[] FixedMaterialTypes =
{
    "Plastic",
    "Paper",
    "Cardboard",
    "Glass",
};

        private static async Task SeedMaterialTypesAsync(AppDbContext context)
        {
            var existingNames = await context.MaterialTypes
                .IgnoreQueryFilters()
                .Select(m => m.Name)
                .ToListAsync();

            var missing = FixedMaterialTypes
                .Where(name => !existingNames.Contains(name, StringComparer.OrdinalIgnoreCase))
                .Select(name => new MaterialType { Name = name, IsActive = true })
                .ToList();

            if (missing.Count == 0)
                return;

            context.MaterialTypes.AddRange(missing);
            await context.SaveChangesAsync();
        }

        private static async Task<ApplicationUser> CreateUserIfMissingAsync(
            UserManager<ApplicationUser> userManager,
            string email, string fullName, string password, string role)
        {
            var existing = await userManager.FindByEmailAsync(email);
            if (existing != null)
                return existing;

            var user = new ApplicationUser
            {
                Email = email,
                UserName = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to create {email}: {errors}");
            }

            await userManager.AddToRoleAsync(user, role);
            return user;
        }

        private static async Task SeedDevelopmentDataAsync(
    AppDbContext context,
    UserManager<ApplicationUser> userManager)
        {
            const string testPassword = "Test@12345";

            // ───── 1) فرع تجريبي ومعه محفظة ─────
            var branch = await context.Branches.FirstOrDefaultAsync(b => b.Name == "Test Branch");
            if (branch is null)
            {
                branch = new Branch
                {
                    Name = "Test Branch",
                    Address = "Al-Salt",
                    Wallet = new Wallet { Balance = 0 }
                };
                context.Branches.Add(branch);
                await context.SaveChangesAsync();
            }

            // ───── 2) مصنع تجريبي ─────
            var factory = await context.Factories.FirstOrDefaultAsync(f => f.Name == "Test Factory");
            if (factory is null)
            {
                factory = new Factory
                {
                    Name = "Test Factory",
                    Address = "Amman",
                    PhoneNumber = "0790000000"
                };
                context.Factories.Add(factory);
                await context.SaveChangesAsync();
            }

            // ───── 3) المواد اللي ما إلها مصنع ← المصنع التجريبي ─────
            var unassigned = await context.MaterialTypes
                .Where(m => m.FactoryId == null)
                .ToListAsync();
            foreach (var material in unassigned)
                material.FactoryId = factory.Id;
            if (unassigned.Count > 0)
                await context.SaveChangesAsync();




            // نقاط تجريبية للمواد اللي لسا ما إلها نقاط
            var withoutPoints = await context.MaterialTypes
                .Where(m => m.PointsPerPickup == 0)
                .ToListAsync();
            foreach (var material in withoutPoints)
                material.PointsPerPickup = 100;
            if (withoutPoints.Count > 0)
                await context.SaveChangesAsync();





            // ───── 4) الحسابات + ربطها ─────
            var branchAdmin = await CreateUserIfMissingAsync(userManager,
                "branchadmin@ecolink.com", "Test Branch Admin", testPassword, AppRoles.BranchAdmin);
            await LinkUserAsync(userManager, branchAdmin, branchId: branch.Id);

            var employee = await CreateUserIfMissingAsync(userManager,
                "employee@ecolink.com", "Test Employee", testPassword, AppRoles.BranchEmployee);
            await LinkUserAsync(userManager, employee, branchId: branch.Id);

            var factoryUser = await CreateUserIfMissingAsync(userManager,
                "factory@ecolink.com", "Test Factory", testPassword, AppRoles.Factory);
            await LinkUserAsync(userManager, factoryUser, factoryId: factory.Id);

            var driverUser = await CreateUserIfMissingAsync(userManager,
                "driver@ecolink.com", "Test Driver", testPassword, AppRoles.Driver);
            await LinkUserAsync(userManager, driverUser, factoryId: factory.Id);

            // ───── 5) سطر السائق ─────
            var hasDriverRow = await context.Drivers
                .IgnoreQueryFilters()
                .AnyAsync(d => d.UserId == driverUser.Id);

            if (!hasDriverRow)
            {
                context.Drivers.Add(new Driver
                {
                    UserId = driverUser.Id,
                    LicenseNumber = "TEST-LIC-001",
                    VehiclePlate = "TEST-001",
                    IsAvailable = true
                });
                await context.SaveChangesAsync();
            }
        }

        private static async Task LinkUserAsync(
            UserManager<ApplicationUser> userManager,
            ApplicationUser user,
            int? branchId = null,
            int? factoryId = null)
        {
            var changed = false;

            if (branchId is not null && user.BranchId is null)
            {
                user.BranchId = branchId;
                changed = true;
            }

            if (factoryId is not null && user.FactoryId is null)
            {
                user.FactoryId = factoryId;
                changed = true;
            }

            if (changed)
                await userManager.UpdateAsync(user);
        }

    }
}