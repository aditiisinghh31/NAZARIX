using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nazarix.Application.DTOs;
using Nazarix.Domain;
using Nazarix.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace Nazarix.IntegrationTests;

public sealed class SqlServerTestcontainersTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [SkippableFact]
    public async Task RealSqlServerContainer_AppliesMigrationsAndEnforcesRowVersionConcurrency()
    {
        Skip.IfNot(IsDockerAvailable(), "Docker daemon is not available on this host.");

        await using var sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .Build();

        await sqlContainer.StartAsync();

        await using var factory = new SqlServerWebApplicationFactory(sqlContainer.GetConnectionString());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<NazarixDbContext>();
            await db.Database.MigrateAsync();
        }

        using var clientA = factory.CreateClient();
        using var clientB = factory.CreateClient();

        var regA = await clientA.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "tc-alice@example.com",
            Password = "Strong!Password1",
            DisplayName = "TC Alice"
        });
        Assert.Equal(HttpStatusCode.Created, regA.StatusCode);
        var authA = await regA.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(authA);

        var regB = await clientB.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "tc-bob@example.com",
            Password = "Strong!Password1",
            DisplayName = "TC Bob"
        });
        Assert.Equal(HttpStatusCode.Created, regB.StatusCode);
        var authB = await regB.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(authB);

        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authA.AccessToken);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authB.AccessToken);

        var createResp = await clientA.PostAsJsonAsync("/api/v1/evidence", new CreateSavedEvidenceRequest
        {
            EvidenceId = "EV-SQL-001",
            RuleId = "URG-001",
            Category = "Urgency pressure",
            Severity = "Medium",
            Evidence = "Hurry",
            Context = "Hurry!",
            SourceStart = 0,
            SourceEnd = 5,
            Explanation = "Pressure wording.",
            Recommendation = "Verify deadline.",
            PageUrl = "https://example.com/item"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<SavedEvidenceDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.False(string.IsNullOrWhiteSpace(created.RowVersion));

        // Cross-user isolation on real SQL Server
        Assert.Equal(HttpStatusCode.Forbidden, (await clientB.GetAsync($"/api/v1/evidence/{created.Id}")).StatusCode);

        // First review update advances SQL Server rowversion
        var firstPatch = await clientA.PatchAsJsonAsync(
            $"/api/v1/evidence/{created.Id}/review",
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Reviewed,
                RowVersion = created.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, firstPatch.StatusCode);

        // Second review update with stale SQL Server rowversion triggers DbUpdateConcurrencyException -> 409 Conflict
        var stalePatch = await clientA.PatchAsJsonAsync(
            $"/api/v1/evidence/{created.Id}/review",
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Dismissed,
                RowVersion = created.RowVersion
            });
        Assert.Equal(HttpStatusCode.Conflict, stalePatch.StatusCode);
    }

    private static bool IsDockerAvailable()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "docker",
                Arguments = "info",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (process is null)
                return false;

            process.WaitForExit(3000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private sealed class SqlServerWebApplicationFactory(string connectionString)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Nazarix", connectionString);
            builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:4200");
            builder.UseSetting("Jwt:Issuer", "Nazarix.Api");
            builder.UseSetting("Jwt:Audience", "Nazarix.Web");
            builder.UseSetting("Jwt:SigningKey", "Testcontainers_SigningKey_AtLeast32BytesLong!");
            builder.UseSetting("Jwt:AccessTokenMinutes", "15");
            builder.UseSetting("Jwt:RefreshTokenDays", "7");
        }
    }
}
