using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nazarix.Application.DTOs;
using Nazarix.Domain;
using Nazarix.Infrastructure.Identity;
using Nazarix.Infrastructure.Persistence;

namespace Nazarix.IntegrationTests;

[Collection("SerialIntegration")]
public sealed class AdminApiIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task AdminEndpoints_EnforceAdminRbac_WriteAuditLogs_AndSimulateWhatIfPrices()
    {
        await using var factory = new NazarixWebApplicationFactory();
        using var adminClient = factory.CreateClient();
        using var consumerClient = factory.CreateClient();

        // Register consumer and admin accounts
        var adminReg = await adminClient.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "admin-test@example.com",
            Password = "Strong!Password1",
            DisplayName = "Admin User"
        });
        Assert.Equal(HttpStatusCode.Created, adminReg.StatusCode);

        var consumerReg = await consumerClient.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "consumer-test@example.com",
            Password = "Strong!Password1",
            DisplayName = "Consumer User"
        });
        Assert.Equal(HttpStatusCode.Created, consumerReg.StatusCode);
        var consumerAuth = await consumerReg.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(consumerAuth);

        // Elevate first account to Admin directly via Identity RoleManager/UserManager in test scope
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            if (!await roleManager.RoleExistsAsync(Roles.Admin))
                await roleManager.CreateAsync(new IdentityRole<Guid>(Roles.Admin));

            var adminUser = await userManager.FindByEmailAsync("admin-test@example.com");
            Assert.NotNull(adminUser);
            await userManager.AddToRoleAsync(adminUser!, Roles.Admin);
        }

        // Re-login admin to receive JWT containing Admin role claim
        var adminLogin = await adminClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "admin-test@example.com",
            Password = "Strong!Password1"
        });
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        var adminAuth = await adminLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(adminAuth);

        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);
        consumerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", consumerAuth.AccessToken);

        // Consumer is blocked from admin endpoints (403 Forbidden)
        Assert.Equal(HttpStatusCode.Forbidden, (await consumerClient.GetAsync("/api/v1/admin/overview")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await consumerClient.GetAsync("/api/v1/admin/users")).StatusCode);

        // Consumer creates an evidence item
        var createdResp = await consumerClient.PostAsJsonAsync("/api/v1/evidence", new CreateSavedEvidenceRequest
        {
            EvidenceId = "EV-ADMIN-01",
            RuleId = "CHG-001",
            Category = "Hidden or additional charges",
            Severity = "High",
            Evidence = "convenience fee",
            Context = "A convenience fee applies.",
            SourceStart = 2,
            SourceEnd = 17,
            Explanation = "Extra charge.",
            Recommendation = "Check total.",
            PageUrl = "https://example.com/cart"
        });
        Assert.Equal(HttpStatusCode.Created, createdResp.StatusCode);
        var createdEvidence = await createdResp.Content.ReadFromJsonAsync<SavedEvidenceDto>(JsonOptions);
        Assert.NotNull(createdEvidence);

        // Admin views overview, grants Reviewer role to consumer, moderates evidence, and verifies AuditLogs
        var overviewResp = await adminClient.GetAsync("/api/v1/admin/overview");
        Assert.Equal(HttpStatusCode.OK, overviewResp.StatusCode);
        var overview = await overviewResp.Content.ReadFromJsonAsync<AdminOverviewResponse>(JsonOptions);
        Assert.NotNull(overview);
        Assert.Equal(2, overview.TotalUsers);

        var roleResp = await adminClient.PutAsJsonAsync(
            $"/api/v1/admin/users/{consumerAuth.User.Id}/roles",
            new UpdateUserRolesRequest { Roles = [Roles.Consumer, Roles.Reviewer] });
        Assert.Equal(HttpStatusCode.OK, roleResp.StatusCode);

        var modResp = await adminClient.PatchAsJsonAsync(
            $"/api/v1/admin/evidence/{createdEvidence.Id}/moderate",
            new AdminModerateEvidenceRequest { ReviewStatus = ReviewStatuses.Reviewed, Reason = "Verified fee" });
        Assert.Equal(HttpStatusCode.OK, modResp.StatusCode);

        var logsResp = await adminClient.GetAsync("/api/v1/admin/audit-logs");
        Assert.Equal(HttpStatusCode.OK, logsResp.StatusCode);
        var logs = await logsResp.Content.ReadFromJsonAsync<List<AuditLogDto>>(JsonOptions);
        Assert.NotNull(logs);
        Assert.Contains(logs, l => l.Action == "UserRolesUpdated");
        Assert.Contains(logs, l => l.Action == "EvidenceModerated");

        // Guest/Public What-If price simulation endpoint
        var simResp = await consumerClient.PostAsJsonAsync("/api/v1/price/simulate", new WhatIfPriceSimulationRequest
        {
            AdvertisedPrice = 1000m,
            ShippingFee = 40m,
            ConvenienceOrHandlingFee = 60m,
            TaxAmount = 100m,
            OptionalAddOnsTotal = 150m,
            MonthlySubscriptionFee = 100m,
            SubscriptionMonths = 3,
            RemoveOptionalAddOns = true,
            AvoidRecurringRenewal = true
        });
        Assert.Equal(HttpStatusCode.OK, simResp.StatusCode);
        var sim = await simResp.Content.ReadFromJsonAsync<WhatIfPriceSimulationResponse>(JsonOptions);
        Assert.NotNull(sim);
        Assert.Equal(1350m, sim.ImmediateCheckoutTotal);
        Assert.Equal(450m, sim.PotentialSavings);
        Assert.Equal(1200m, sim.WhatIfAdjustedTotal);
    }

    [Fact]
    public async Task ApplyStartupDatabaseTasksAsync_WhenAdminSeedConfigured_BootstrapsAdminAccountIdempotently()
    {
        await using var factory = new NazarixWebApplicationFactory();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:ApplyMigrationsOnStartup"] = "false",
                ["AdminSeed:Email"] = "seeded-admin@example.com",
                ["AdminSeed:Password"] = "SeededAdmin!Pass1",
                ["AdminSeed:DisplayName"] = "Seeded Admin"
            })
            .Build();

        await factory.Services.ApplyStartupDatabaseTasksAsync(config);
        // Second invocation must be idempotent
        await factory.Services.ApplyStartupDatabaseTasksAsync(config);

        using var client = factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "seeded-admin@example.com",
            Password = "SeededAdmin!Pass1"
        });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(auth);
        Assert.Contains(Roles.Admin, auth.User.Roles);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var overviewResp = await client.GetAsync("/api/v1/admin/overview");
        Assert.Equal(HttpStatusCode.OK, overviewResp.StatusCode);
    }
}
