using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Nazarix.Api.Middleware;
using Nazarix.Application.Services;
using Nazarix.Domain;
using Nazarix.Infrastructure;
using Nazarix.Infrastructure.Identity;
using Serilog;

namespace Nazarix.Api;

public static class Policies
{
    public const string EvidenceOwner = "EvidenceOwner";
    public const string ReviewerOrAdmin = "ReviewerOrAdmin";
    public const string AdminOnly = "AdminOnly";
}

public static class NazarixApiExtensions
{
    public const string CorsPolicyName = "FrontendCors";
    public const string ApiVersionHeaderName = "X-Api-Version";

    public static WebApplicationBuilder AddNazarixApi(this WebApplicationBuilder builder)
    {
        builder.Services.AddSerilog((services, loggerConfiguration) =>
            loggerConfiguration
                .ReadFrom.Configuration(builder.Configuration)
                .ReadFrom.Services(services));

        var configuredOrigins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>();

        var allowedOrigins = (configuredOrigins is { Length: > 0 }
            ? configuredOrigins
            : builder.Environment.IsDevelopment()
                ? ["http://localhost:4200"]
                : [])
            .Select(NormalizeCorsOrigin)
            .Where(origin => !string.IsNullOrEmpty(origin))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicyName, policy =>
            {
                if (allowedOrigins.Length > 0)
                {
                    policy.WithOrigins(allowedOrigins)
                        .WithHeaders("Content-Type", "Accept", ApiVersionHeaderName, "Authorization", CorrelationIdMiddleware.HeaderName)
                        .WithMethods("GET", "POST", "PATCH", "DELETE", "OPTIONS")
                        .WithExposedHeaders("api-supported-versions", "api-deprecated-versions", CorrelationIdMiddleware.HeaderName);
                }
            });
        });

        builder.Services
            .AddControllers()
            .AddApplicationPart(typeof(NazarixApiExtensions).Assembly);

        builder.Services
            .AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.AssumeDefaultVersionWhenUnspecified = true;
                options.ReportApiVersions = true;
                options.ApiVersionReader = ApiVersionReader.Combine(
                    new UrlSegmentApiVersionReader(),
                    new HeaderApiVersionReader(ApiVersionHeaderName));
            })
            .AddMvc()
            .AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = true;
            })
            .AddOpenApi();

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        builder.Services.AddScoped<IEvidenceService, EvidenceService>();
        builder.Services.AddScoped<IEvidenceReportService, EvidenceReportService>();
        builder.Services.AddScoped<IPriceAnalysisService, PriceAnalysisService>();
        builder.Services.AddScoped<IVisualTruthService, VisualTruthService>();
        builder.Services.AddScoped<IEthicalMirrorService, EthicalMirrorService>();
        builder.Services.AddScoped<IConsumerGuardianService, ConsumerGuardianService>();
        builder.Services.AddInfrastructure(builder.Configuration);

        var jwtOptions = builder.Configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>() ?? new JwtOptions();

        if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey) || jwtOptions.SigningKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey is not configured or is shorter than 32 characters. " +
                "Set Jwt__SigningKey via environment variables or dotnet user-secrets.");
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));

        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = ClaimTypes.NameIdentifier,
                    RoleClaimType = ClaimTypes.Role
                };
            });

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(Policies.EvidenceOwner, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole(Roles.Consumer, Roles.Reviewer, Roles.Admin))
            .AddPolicy(Policies.ReviewerOrAdmin, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole(Roles.Reviewer, Roles.Admin))
            .AddPolicy(Policies.AdminOnly, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole(Roles.Admin));

        return builder;
    }

    public static WebApplication UseNazarixApi(this WebApplication app)
    {
        if (app.Configuration.GetValue("Http:TrustReverseProxyHeaders", true))
        {
            var forwardedOptions = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            };
            forwardedOptions.KnownIPNetworks.Clear();
            forwardedOptions.KnownProxies.Clear();
            app.UseForwardedHeaders(forwardedOptions);
        }

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseExceptionHandler();

        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate =
                "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                var correlationId = httpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
                    ?? httpContext.TraceIdentifier;
                diagnosticContext.Set("CorrelationId", correlationId);
                diagnosticContext.Set("TraceId", Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier);
                diagnosticContext.Set("RequestPath", httpContext.Request.Path.Value ?? "/");

                var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? httpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
                if (Guid.TryParse(userId, out var parsedUserId))
                {
                    diagnosticContext.Set("UserId", parsedUserId);
                }
            };
        });

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().WithDocumentPerVersion();
        }
        else
        {
            if (app.Configuration.GetValue("Http:EnableHsts", false))
            {
                app.UseHsts();
            }

            if (app.Configuration.GetValue("Http:RequireHttpsRedirection", false))
            {
                app.UseHttpsRedirection();
            }
        }

        app.UseStatusCodePages();
        app.UseCors(CorsPolicyName);
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }

    private static string NormalizeCorsOrigin(string origin)
    {
        var trimmed = origin?.Trim().TrimEnd('/') ?? string.Empty;
        if (string.IsNullOrEmpty(trimmed))
        {
            return string.Empty;
        }

        if (trimmed.Contains("://", StringComparison.Ordinal))
        {
            return trimmed;
        }

        var scheme = trimmed.StartsWith("localhost", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("127.0.0.1", StringComparison.Ordinal)
            ? "http"
            : "https";
        return $"{scheme}://{trimmed}";
    }
}
