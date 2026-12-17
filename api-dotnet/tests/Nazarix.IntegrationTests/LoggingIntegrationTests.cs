using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Nazarix.Api;
using Nazarix.Api.Middleware;
using Nazarix.Application.DTOs;
using Nazarix.Infrastructure.Persistence;
using Serilog;

namespace Nazarix.IntegrationTests;

[Collection("SerialIntegration")]
public sealed class LoggingIntegrationTests
{
    private const string TestSigningKey = "LoggingIntegrationTestKey_AtLeast32BytesLong!";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task CorrelationIdAndRedactedAuthLogs_WritesStructuredFileWithoutSensitiveData()
    {
        var tempLogDir = Path.Combine(Path.GetTempPath(), $"nazarix-log-int-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempLogDir);
        var logFilePath = Path.Combine(tempLogDir, "nazarix-.log");

        try
        {
            const string secretPassword = "Super!SecretPassword99";
            const string userEmail = "logtest@example.com";
            AuthResponse? registered;

            await using (var app = await CreateLoggingTestHostAsync(logFilePath, Environments.Development))
            {
                using var client = CreateClient(app);

                var healthReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/health");
                healthReq.Headers.Add(CorrelationIdMiddleware.HeaderName, "trace-check-001");
                var healthResp = await client.SendAsync(healthReq);

                Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);
                Assert.True(healthResp.Headers.TryGetValues(CorrelationIdMiddleware.HeaderName, out var echoed));
                Assert.Contains("trace-check-001", echoed);

                // Register and login, verifying response generates correlation ID when omitted
                var regResp = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
                {
                    Email = userEmail,
                    Password = secretPassword,
                    DisplayName = "Log Tester"
                });
                Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
                Assert.True(regResp.Headers.Contains(CorrelationIdMiddleware.HeaderName));

                registered = await regResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
                Assert.NotNull(registered);
            }

            await Log.CloseAndFlushAsync();

            var logFiles = Directory.GetFiles(tempLogDir, "nazarix-*.log");
            Assert.NotEmpty(logFiles);
            var logs = string.Join("\n", logFiles.Select(File.ReadAllText));

            Assert.Contains("trace-check-001", logs);
            Assert.Contains(registered!.User.Id.ToString(), logs);

            // Never log passwords, email PII, JWTs, or refresh tokens
            Assert.DoesNotContain(secretPassword, logs);
            Assert.DoesNotContain(userEmail, logs);
            Assert.DoesNotContain(registered.AccessToken, logs);
            Assert.DoesNotContain(registered.RefreshToken, logs);
        }
        finally
        {
            if (Directory.Exists(tempLogDir))
            {
                Directory.Delete(tempLogDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task ProductionUnhandledException_LogsErrorAndReturnsSanitizedProblemDetails()
    {
        var tempLogDir = Path.Combine(Path.GetTempPath(), $"nazarix-log-err-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempLogDir);
        var logFilePath = Path.Combine(tempLogDir, "nazarix-.log");

        try
        {
            await using (var app = await CreateLoggingTestHostAsync(
                logFilePath,
                Environments.Production,
                mapThrowEndpoint: true))
            {
                using var client = CreateClient(app);

                var req = new HttpRequestMessage(HttpMethod.Get, "/api/test-boom");
                req.Headers.Add(CorrelationIdMiddleware.HeaderName, "boom-corr-99");
                var resp = await client.SendAsync(req);

                Assert.Equal(HttpStatusCode.InternalServerError, resp.StatusCode);
                var body = await resp.Content.ReadAsStringAsync();
                Assert.DoesNotContain("Sensitive internal failure detail", body);
            }

            await Log.CloseAndFlushAsync();

            var logFiles = Directory.GetFiles(tempLogDir, "nazarix-*.log");
            Assert.NotEmpty(logFiles);
            var logs = string.Join("\n", logFiles.Select(File.ReadAllText));

            Assert.Contains("boom-corr-99", logs);
            Assert.Contains("Sensitive internal failure detail", logs);
        }
        finally
        {
            if (Directory.Exists(tempLogDir))
            {
                Directory.Delete(tempLogDir, recursive: true);
            }
        }
    }

    private static HttpClient CreateClient(WebApplication app)
    {
        var address = app.Services
            .GetRequiredService<IServer>()
            .Features
            .Get<IServerAddressesFeature>()!
            .Addresses
            .First();

        return new HttpClient { BaseAddress = new Uri(address) };
    }

    private static async Task<WebApplication> CreateLoggingTestHostAsync(
        string logFilePath,
        string environmentName,
        bool mapThrowEndpoint = false)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environmentName
        });

        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Nazarix"] = "Server=localhost,1433;Database=NazarixTest;Trusted_Connection=False;",
            ["Cors:AllowedOrigins:0"] = "http://localhost:4200",
            ["Jwt:Issuer"] = "Nazarix.Api",
            ["Jwt:Audience"] = "Nazarix.Web",
            ["Jwt:SigningKey"] = TestSigningKey,
            ["Jwt:AccessTokenMinutes"] = "15",
            ["Jwt:RefreshTokenDays"] = "7",
            ["Serilog:WriteTo:1:Args:path"] = logFilePath
        });

        builder.AddNazarixApi();

        builder.Services.RemoveAll<IDbContextOptionsConfiguration<NazarixDbContext>>();
        builder.Services.RemoveAll<DbContextOptions<NazarixDbContext>>();
        builder.Services.AddDbContext<NazarixDbContext>(options =>
            options.UseInMemoryDatabase($"NazarixLogTest_{Guid.NewGuid():N}"));

        var app = builder.Build();
        app.UseNazarixApi();

        if (mapThrowEndpoint)
        {
            app.MapGet("/api/test-boom", (HttpContext _) =>
                throw new InvalidOperationException("Sensitive internal failure detail"));
        }

        await app.StartAsync();
        return app;
    }
}
