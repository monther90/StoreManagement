using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StoreManagement.Common.Constants;
using StoreManagement.Models;

namespace StoreManagement.Data.Seed;

/// <summary>
/// Seeds required V1 Identity roles and a development-only default Admin account.
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, IHostEnvironment env)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        try
        {
            var pendingMigrations = await db.Database.GetPendingMigrationsAsync();
            if (pendingMigrations.Any())
            {
                logger.LogWarning("Database has pending migrations. Run 'dotnet ef database update' before seeding Identity data.");
                return;
            }

            foreach (var roleName in new[] { AppRoles.Admin, AppRoles.Manager })
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            if (env.IsDevelopment() && !await userManager.Users.AnyAsync())
            {
                var email = configuration["SeedAdmin:Email"] ?? "admin@store.local";
                var userName = configuration["SeedAdmin:UserName"] ?? "admin";
                var displayName = configuration["SeedAdmin:DisplayName"] ?? "Store Admin";
                var password = configuration["SeedAdmin:Password"];

                if (string.IsNullOrWhiteSpace(password))
                {
                    logger.LogInformation("SeedAdmin:Password not configured; skipping initial Admin user seed.");
                    return;
                }

                var adminUser = new ApplicationUser
                {
                    UserName = userName,
                    Email = email,
                    DisplayName = displayName,
                    IsActive = true,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(adminUser, password);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
                    logger.LogInformation("Seeded development Admin user '{UserName}'.", userName);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Skipped Identity seeding (database may not exist or be unreachable yet).");
        }
    }
}
