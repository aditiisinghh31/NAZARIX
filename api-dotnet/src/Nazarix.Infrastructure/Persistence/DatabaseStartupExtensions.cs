using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nazarix.Domain;
using Nazarix.Infrastructure.Identity;

namespace Nazarix.Infrastructure.Persistence;

public static class DatabaseStartupExtensions
{
    public static async Task ApplyStartupDatabaseTasksAsync(
        this IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var applyMigrations = configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup");
        var adminEmail = configuration["AdminSeed:Email"]?.Trim();
        var adminPassword = configuration["AdminSeed:Password"];
        var adminDisplayName = configuration["AdminSeed:DisplayName"]?.Trim();

        if (!applyMigrations && string.IsNullOrWhiteSpace(adminEmail))
        {
            return;
        }

        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Nazarix.Startup");

        if (applyMigrations)
        {
            var db = scope.ServiceProvider.GetRequiredService<NazarixDbContext>();
            if (db.Database.IsRelational())
            {
                logger.LogInformation("Applying pending EF Core SQL Server migrations...");
                await db.Database.MigrateAsync(cancellationToken);
            }
        }

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            foreach (var role in Roles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                }
            }

            var user = await userManager.FindByEmailAsync(adminEmail);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = adminEmail,
                    Email = adminEmail,
                    DisplayName = string.IsNullOrWhiteSpace(adminDisplayName) ? "NAZARIX Admin" : adminDisplayName,
                    EmailConfirmed = true
                };

                var created = await userManager.CreateAsync(user, adminPassword);
                if (!created.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to seed AdminSeed user: {string.Join(" ", created.Errors.Select(e => e.Description))}");
                }
            }

            foreach (var role in Roles.All)
            {
                if (!await userManager.IsInRoleAsync(user, role))
                {
                    await userManager.AddToRoleAsync(user, role);
                }
            }

            logger.LogInformation("Verified AdminSeed bootstrap roles for {AdminEmail}.", adminEmail);
        }
    }
}
