using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nazarix.Application.DTOs;
using Nazarix.Domain;
using Nazarix.Infrastructure.Identity;
using Nazarix.Infrastructure.Persistence;

namespace Nazarix.IntegrationTests;

public sealed class NazarixWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"NazarixTestDb_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Nazarix", "Server=localhost,1433;Database=NazarixTest;Trusted_Connection=False;");
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:4200");
        builder.UseSetting("Jwt:Issuer", "Nazarix.Api");
        builder.UseSetting("Jwt:Audience", "Nazarix.Web");
        builder.UseSetting("Jwt:SigningKey", "WebApplicationFactory_SigningKey_AtLeast32Bytes!");
        builder.UseSetting("Jwt:AccessTokenMinutes", "15");
        builder.UseSetting("Jwt:RefreshTokenDays", "7");
        builder.UseSetting("Serilog:WriteTo:1:Args:path", Path.Combine(Path.GetTempPath(), "nazarix-waf-suite-.log"));

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<NazarixDbContext>>();
            services.RemoveAll<DbContextOptions<NazarixDbContext>>();

            services.AddDbContext<NazarixDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }
}

[Collection("SerialIntegration")]
public sealed class WebApplicationFactoryIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task EndToEnd_WithRealIdentityAndEfCoreInMemoryRepository_EnforcesAuthAndOwnership()
    {
        await using var factory = new NazarixWebApplicationFactory();
        using var clientA = factory.CreateClient();
        using var clientB = factory.CreateClient();

        // Health endpoint works through real DatabaseHealthChecker
        var health = await clientA.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        // Register real Identity users (Alice and Bob)
        var regA = await clientA.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "ef-alice@example.com",
            Password = "Strong!Password1",
            DisplayName = "EF Alice"
        });
        Assert.Equal(HttpStatusCode.Created, regA.StatusCode);
        var authA = await regA.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(authA);

        var regB = await clientB.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "ef-bob@example.com",
            Password = "Strong!Password1",
            DisplayName = "EF Bob"
        });
        Assert.Equal(HttpStatusCode.Created, regB.StatusCode);
        var authB = await regB.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(authB);

        // Login with real PBKDF2 password verification + refresh rotation
        var loginResp = await clientA.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "ef-alice@example.com",
            Password = "Strong!Password1"
        });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var loggedInA = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(loggedInA);

        var refreshResp = await clientA.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = loggedInA.RefreshToken
        });
        Assert.Equal(HttpStatusCode.OK, refreshResp.StatusCode);
        var refreshedA = await refreshResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(refreshedA);

        // Replay old revoked token is rejected
        var replay = await clientA.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = loggedInA.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        // Re-login after reuse revocation and persist evidence in real EF DbContext
        var reloginA = await (await clientA.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "ef-alice@example.com",
            Password = "Strong!Password1"
        })).Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(reloginA);

        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reloginA.AccessToken);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authB.AccessToken);

        var createResp = await clientA.PostAsJsonAsync("/api/v1/evidence", new CreateSavedEvidenceRequest
        {
            EvidenceId = "EV-EF-001",
            RuleId = "URG-001",
            Category = "Urgency pressure",
            Severity = "Medium",
            Evidence = "Hurry",
            Context = "Hurry!",
            SourceStart = 0,
            SourceEnd = 5,
            Explanation = "Pressure wording.",
            Recommendation = "Verify.",
            PageUrl = "https://example.com/item"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<SavedEvidenceDto>(JsonOptions);
        Assert.NotNull(created);

        // Cross-user isolation via real SavedEvidenceRepository
        Assert.Equal(HttpStatusCode.Forbidden, (await clientB.GetAsync($"/api/v1/evidence/{created.Id}")).StatusCode);

        var listB = await clientB.GetFromJsonAsync<EvidenceListResponse>("/api/v1/evidence", JsonOptions);
        Assert.NotNull(listB);
        Assert.Equal(0, listB.TotalRecords);

        // Owner updates review status & deletes
        var patchResp = await clientA.PatchAsJsonAsync(
            $"/api/v1/evidence/{created.Id}/review",
            new UpdateEvidenceReviewRequest { ReviewStatus = ReviewStatuses.Reviewed });
        Assert.Equal(HttpStatusCode.OK, patchResp.StatusCode);

        // Consumer cannot access audit endpoint (403); promote Bob to Reviewer and verify 200
        Assert.Equal(HttpStatusCode.Forbidden, (await clientB.GetAsync("/api/v1/evidence/audit")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            if (!await roleMgr.RoleExistsAsync(Roles.Reviewer))
            {
                await roleMgr.CreateAsync(new IdentityRole<Guid>(Roles.Reviewer));
            }
            var bobUser = await userMgr.FindByEmailAsync("ef-bob@example.com");
            Assert.NotNull(bobUser);
            await userMgr.AddToRoleAsync(bobUser, Roles.Reviewer);
        }

        var bobReviewerAuth = await (await clientB.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "ef-bob@example.com",
            Password = "Strong!Password1"
        })).Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(bobReviewerAuth);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bobReviewerAuth.AccessToken);

        var auditResp = await clientB.GetAsync("/api/v1/evidence/audit");
        Assert.Equal(HttpStatusCode.OK, auditResp.StatusCode);

        // Alice deletes and clears
        Assert.Equal(HttpStatusCode.NoContent, (await clientA.DeleteAsync($"/api/v1/evidence/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clientA.GetAsync($"/api/v1/evidence/{created.Id}")).StatusCode);

        // Logout revokes token
        var logoutResp = await clientA.PostAsJsonAsync("/api/v1/auth/logout", new LogoutRequest
        {
            RefreshToken = reloginA.RefreshToken
        });
        Assert.Equal(HttpStatusCode.NoContent, logoutResp.StatusCode);
    }
}
