using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nazarix.Application.Abstractions;
using Nazarix.Application.Services;
using Nazarix.Infrastructure.Identity;
using Nazarix.Infrastructure.Ocr;
using Nazarix.Infrastructure.Persistence;
using Nazarix.Infrastructure.Persistence.Repositories;
using Nazarix.Infrastructure.Reporting;

namespace Nazarix.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Nazarix");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Database connection string 'Nazarix' is not configured. " +
                "Set ConnectionStrings__Nazarix via environment variables or dotnet user-secrets.");
        }

        services.AddDbContext<NazarixDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sqlOptions => sqlOptions.EnableRetryOnFailure(maxRetryCount: 3)));

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<NazarixDbContext>();

        services.AddScoped<ISavedEvidenceRepository, SavedEvidenceRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<ILegacyEvidenceRepository, LegacyEvidenceRepository>();
        services.AddScoped<IDatabaseHealthChecker, DatabaseHealthChecker>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddSingleton<IOcrProvider, TesseractCliOcrProvider>();
        services.AddSingleton<IEvidencePdfReportGenerator, QuestPdfEvidenceReportGenerator>();

        return services;
    }
}
