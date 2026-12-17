using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Nazarix.Api;
using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Application.Services;
using Nazarix.Domain;
using Nazarix.Infrastructure.Identity;

namespace Nazarix.IntegrationTests;

[CollectionDefinition("SerialIntegration", DisableParallelization = true)]
public sealed class SerialIntegrationCollection;

[Collection("SerialIntegration")]
public sealed class EvidenceApiIntegrationTests
{
    private const string TestSigningKey = "IntegrationTestSigningKey_MustBeAtLeast32BytesLong!";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public void AddNazarixApi_WithoutConnectionStringOrSigningKey_ThrowsHelpfulException()
    {
        var missingConn = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development
        });
        missingConn.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Nazarix"] = "",
            ["Jwt:SigningKey"] = TestSigningKey
        });
        var exConn = Assert.Throws<InvalidOperationException>(() => missingConn.AddNazarixApi());
        Assert.Contains("Nazarix", exConn.Message);

        var missingJwt = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development
        });
        missingJwt.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Nazarix"] = "Server=localhost,1433;Database=NazarixTest;",
            ["Jwt:SigningKey"] = "too-short"
        });
        var exJwt = Assert.Throws<InvalidOperationException>(() => missingJwt.AddNazarixApi());
        Assert.Contains("Jwt:SigningKey", exJwt.Message);
    }

    [Fact]
    public async Task HealthEndpoint_RemainsPublicAndReflectsDatabaseState()
    {
        await using var connectedHost = await CreateTestHostAsync(databaseConnected: true);
        using var connectedClient = CreateClient(connectedHost);

        var okResponse = await connectedClient.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, okResponse.StatusCode);

        await using var disconnectedHost = await CreateTestHostAsync(databaseConnected: false);
        using var disconnectedClient = CreateClient(disconnectedHost);

        var degradedResponse = await disconnectedClient.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, degradedResponse.StatusCode);
    }

    [Fact]
    public async Task Security_UnauthenticatedInvalidAndExpiredTokens_Return401()
    {
        await using var app = await CreateTestHostAsync();
        using var client = CreateClient(app);

        // Unauthenticated requests to protected endpoints
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/evidence")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/evidence", SampleRequest())).StatusCode);

        // Garbage token
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/evidence")).StatusCode);

        // Wrong signing key token
        var wrongKeyToken = CreateCustomJwt(
            Guid.NewGuid(),
            [Roles.Consumer],
            signingKey: "DifferentInvalidSigningKey_AtLeast32BytesLong!",
            expiresAtUtc: DateTime.UtcNow.AddMinutes(10));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", wrongKeyToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/evidence")).StatusCode);

        // Expired token signed with valid key
        var expiredToken = CreateCustomJwt(
            Guid.NewGuid(),
            [Roles.Consumer],
            signingKey: TestSigningKey,
            expiresAtUtc: DateTime.UtcNow.AddMinutes(-5));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expiredToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/evidence")).StatusCode);
    }

    [Fact]
    public async Task AuthFlow_RegisterLoginRefreshReuseProtectionAndLogout_WorksEndToEnd()
    {
        await using var app = await CreateTestHostAsync();
        using var client = CreateClient(app);

        var registerResponse = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "alice@example.com",
            Password = "Strong!Password1",
            DisplayName = "Alice"
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var registered = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(registered);
        Assert.Equal("alice@example.com", registered.User.Email);
        Assert.Contains(Roles.Consumer, registered.User.Roles);

        // Duplicate registration rejected
        var duplicate = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "alice@example.com",
            Password = "Strong!Password1",
            DisplayName = "Alice"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        // Wrong password rejected
        var badLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "alice@example.com",
            Password = "WrongPassword!"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, badLogin.StatusCode);

        // Valid login succeeds
        var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "alice@example.com",
            Password = "Strong!Password1"
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loggedIn = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(loggedIn);

        // /auth/me with Bearer token
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loggedIn.AccessToken);
        var meResponse = await client.GetFromJsonAsync<UserProfileDto>("/api/v1/auth/me", JsonOptions);
        Assert.NotNull(meResponse);
        Assert.Equal("Alice", meResponse.DisplayName);

        // Refresh rotates token
        var refreshResponse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = loggedIn.RefreshToken
        });
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var refreshed = await refreshResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(refreshed);
        Assert.NotEqual(loggedIn.RefreshToken, refreshed.RefreshToken);

        // Replaying old revoked refresh token fails and revokes rotated token too
        var replayResponse = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = loggedIn.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);

        var postReplayRefresh = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = refreshed.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, postReplayRefresh.StatusCode);

        // Fresh login + logout revokes token
        var login2 = await (await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = "alice@example.com",
            Password = "Strong!Password1"
        })).Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(login2);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login2.AccessToken);
        var logoutResp = await client.PostAsJsonAsync("/api/v1/auth/logout", new LogoutRequest
        {
            RefreshToken = login2.RefreshToken
        });
        Assert.Equal(HttpStatusCode.NoContent, logoutResp.StatusCode);

        var refreshAfterLogout = await client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest
        {
            RefreshToken = login2.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterLogout.StatusCode);
    }

    [Fact]
    public async Task EvidenceIsolationAndRoleAuthorization_EnforcesOwnerAndRoleBoundaries()
    {
        await using var app = await CreateTestHostAsync();
        using var clientA = CreateClient(app);
        using var clientB = CreateClient(app);
        using var reviewerClient = CreateClient(app);

        var authA = await RegisterAndAuthenticateAsync(clientA, "ownerA@example.com", "Owner A");
        var authB = await RegisterAndAuthenticateAsync(clientB, "ownerB@example.com", "Owner B");

        // User A creates evidence
        var createA = await clientA.PostAsJsonAsync("/api/v1/evidence", SampleRequest());
        Assert.Equal(HttpStatusCode.Created, createA.StatusCode);
        var itemA = await createA.Content.ReadFromJsonAsync<SavedEvidenceDto>(JsonOptions);
        Assert.NotNull(itemA);
        Assert.Equal(authA.User.Id, itemA.OwnerId);

        // User B creates own evidence
        var createB = await clientB.PostAsJsonAsync("/api/evidence", SampleRequest());
        Assert.Equal(HttpStatusCode.Created, createB.StatusCode);
        var itemB = await createB.Content.ReadFromJsonAsync<SavedEvidenceDto>(JsonOptions);
        Assert.NotNull(itemB);
        Assert.Equal(authB.User.Id, itemB.OwnerId);

        // User B sees only their own record in list
        var listB = await clientB.GetFromJsonAsync<EvidenceListResponse>("/api/evidence", JsonOptions);
        Assert.NotNull(listB);
        Assert.Single(listB.Records);
        Assert.Equal(itemB.Id, listB.Records[0].Id);

        // Cross-user access by User B to User A's record returns 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, (await clientB.GetAsync($"/api/evidence/{itemA.Id}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await clientB.PatchAsJsonAsync(
                $"/api/evidence/{itemA.Id}/review",
                new UpdateEvidenceReviewRequest { ReviewStatus = ReviewStatuses.Dismissed })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await clientB.DeleteAsync($"/api/evidence/{itemA.Id}")).StatusCode);

        // User B clearing own collection leaves User A's record intact
        var clearB = await clientB.DeleteAsync("/api/evidence?confirm=true");
        Assert.Equal(HttpStatusCode.OK, clearB.StatusCode);
        var listA = await clientA.GetFromJsonAsync<EvidenceListResponse>("/api/evidence", JsonOptions);
        Assert.NotNull(listA);
        Assert.Single(listA.Records);

        // Role restriction: Consumer cannot access /api/v1/evidence/audit (403), Reviewer can (200)
        Assert.Equal(HttpStatusCode.Forbidden, (await clientA.GetAsync("/api/v1/evidence/audit")).StatusCode);

        var reviewerToken = CreateCustomJwt(
            Guid.NewGuid(),
            [Roles.Reviewer],
            TestSigningKey,
            DateTime.UtcNow.AddMinutes(10));
        reviewerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reviewerToken);
        var auditResponse = await reviewerClient.GetAsync("/api/v1/evidence/audit");
        Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);
        var auditList = await auditResponse.Content.ReadFromJsonAsync<EvidenceListResponse>(JsonOptions);
        Assert.NotNull(auditList);
        Assert.Single(auditList.Records);
    }

    [Fact]
    public async Task VersioningCorsAndValidation_PreservedWithAuthEnabled()
    {
        await using var app = await CreateTestHostAsync();
        using var client = CreateClient(app);

        await RegisterAndAuthenticateAsync(client, "ver@example.com", "Version Tester");

        // Header-based versioning
        var headerReq = new HttpRequestMessage(HttpMethod.Get, "/api/evidence");
        headerReq.Headers.Add(NazarixApiExtensions.ApiVersionHeaderName, "1.0");
        headerReq.Headers.Authorization = client.DefaultRequestHeaders.Authorization;
        var headerResp = await client.SendAsync(headerReq);
        Assert.Equal(HttpStatusCode.OK, headerResp.StatusCode);
        Assert.True(headerResp.Headers.TryGetValues("api-supported-versions", out var versions));
        Assert.Contains("1.0", versions);

        // Validation errors return 400
        var invalidPost = await client.PostAsJsonAsync("/api/v1/evidence", new CreateSavedEvidenceRequest
        {
            EvidenceId = "",
            RuleId = "URG-001",
            Category = "Urgency pressure",
            Severity = "Invalid",
            Evidence = "Hurry",
            SourceStart = 10,
            SourceEnd = 5,
            Explanation = "Exp",
            Recommendation = "Rec",
            PageUrl = "not-a-url"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidPost.StatusCode);

        // Unconfirmed bulk clear returns 400
        Assert.Equal(HttpStatusCode.BadRequest, (await client.DeleteAsync("/api/evidence")).StatusCode);

        // Unsupported versions
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/v2/evidence")).StatusCode);

        // CORS allows Authorization & X-Api-Version from localhost:4200 and rejects unknown origin
        var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/evidence");
        preflight.Headers.Add("Origin", "http://localhost:4200");
        preflight.Headers.Add("Access-Control-Request-Method", "GET");
        preflight.Headers.Add("Access-Control-Request-Headers", "authorization,content-type,x-api-version");
        var preflightResp = await client.SendAsync(preflight);
        Assert.True(preflightResp.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowed));
        Assert.Contains("http://localhost:4200", allowed);

        var blockedPreflight = new HttpRequestMessage(HttpMethod.Options, "/api/evidence");
        blockedPreflight.Headers.Add("Origin", "https://evil.example");
        blockedPreflight.Headers.Add("Access-Control-Request-Method", "GET");
        Assert.False((await client.SendAsync(blockedPreflight)).Headers.Contains("Access-Control-Allow-Origin"));

        // OpenAPI v1 spec renders in Development
        var openApiResp = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApiResp.StatusCode);

        // Price analysis works for guest/versioned routes and validates negative inputs
        var priceResp = await client.PostAsJsonAsync("/api/v1/price/analyze", new AnalyzePriceRequest
        {
            OriginalPrice = 100m,
            FinalPrice = 125m
        });
        Assert.Equal(HttpStatusCode.OK, priceResp.StatusCode);
        var priceData = await priceResp.Content.ReadFromJsonAsync<PriceAnalysisResponse>(JsonOptions);
        Assert.NotNull(priceData);
        Assert.True(priceData.PriceIncreased);
        Assert.Equal(25m, priceData.Difference);
        Assert.Equal(25m, priceData.PercentageChange);

        var invalidPrice = await client.PostAsJsonAsync("/api/price/analyze", new AnalyzePriceRequest
        {
            OriginalPrice = -10m,
            FinalPrice = 50m
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidPrice.StatusCode);
    }

    [Fact]
    public async Task OptimisticConcurrency_StaleRowVersion_Returns409ProblemDetails_WhileFreshTokenSucceeds()
    {
        await using var app = await CreateTestHostAsync();
        using var client = CreateClient(app);

        await RegisterAndAuthenticateAsync(client, "concurrency@example.com", "Concurrent User");

        var createResp = await client.PostAsJsonAsync("/api/v1/evidence", SampleRequest());
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<SavedEvidenceDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.False(string.IsNullOrWhiteSpace(created.RowVersion));

        // First concurrent writer succeeds with initial RowVersion
        var firstPatch = await client.PatchAsJsonAsync(
            $"/api/v1/evidence/{created.Id}/review",
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Reviewed,
                RowVersion = created.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, firstPatch.StatusCode);
        var updated = await firstPatch.Content.ReadFromJsonAsync<SavedEvidenceDto>(JsonOptions);
        Assert.NotNull(updated);
        Assert.NotEqual(created.RowVersion, updated.RowVersion);

        // Second concurrent writer using stale RowVersion receives 409 Conflict with ProblemDetails
        var stalePatch = await client.PatchAsJsonAsync(
            $"/api/v1/evidence/{created.Id}/review",
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Dismissed,
                RowVersion = created.RowVersion
            });
        Assert.Equal(HttpStatusCode.Conflict, stalePatch.StatusCode);
        var problem = await stalePatch.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(409, problem.GetProperty("status").GetInt32());
        Assert.Equal("Concurrency conflict", problem.GetProperty("title").GetString());
        Assert.Contains("modified by another request", problem.GetProperty("detail").GetString());

        // Malformed RowVersion returns 400 BadRequest
        var malformedPatch = await client.PatchAsJsonAsync(
            $"/api/v1/evidence/{created.Id}/review",
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Dismissed,
                RowVersion = "invalid-token!!!"
            });
        Assert.Equal(HttpStatusCode.BadRequest, malformedPatch.StatusCode);

        // Retry with fresh RowVersion succeeds
        var retryPatch = await client.PatchAsJsonAsync(
            $"/api/v1/evidence/{created.Id}/review",
            new UpdateEvidenceReviewRequest
            {
                ReviewStatus = ReviewStatuses.Dismissed,
                RowVersion = updated.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, retryPatch.StatusCode);
    }

    private static async Task<AuthResponse> RegisterAndAuthenticateAsync(
        HttpClient client,
        string email,
        string displayName)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = email,
            Password = "Strong!Password1",
            DisplayName = displayName
        });
        resp.EnsureSuccessStatusCode();
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions)
            ?? throw new InvalidOperationException("Auth response missing.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return auth;
    }

    private static CreateSavedEvidenceRequest SampleRequest() => new()
    {
        EvidenceId = "EV-URG-001-0",
        RuleId = "URG-001",
        Category = "Urgency pressure",
        Severity = "Medium",
        Evidence = "Hurry",
        Context = "Hurry! Only 2 items left in stock.",
        SourceStart = 0,
        SourceEnd = 5,
        Explanation = "Time-sensitive pressure.",
        Recommendation = "Verify deadline.",
        PageUrl = "https://shop.example/product/42"
    };

    private static string CreateCustomJwt(
        Guid userId,
        IReadOnlyList<string> roles,
        string signingKey,
        DateTime expiresAtUtc)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, "test@example.com")
        };
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "Nazarix.Api",
            audience: "Nazarix.Web",
            claims: claims,
            notBefore: expiresAtUtc.AddMinutes(-10),
            expires: expiresAtUtc,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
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

    private static async Task<WebApplication> CreateTestHostAsync(bool databaseConnected = true)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development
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
            ["Serilog:WriteTo:1:Args:path"] = Path.Combine(Path.GetTempPath(), "nazarix-test-suite-.log")
        });

        builder.AddNazarixApi();

        builder.Services.RemoveAll<ISavedEvidenceRepository>();
        builder.Services.RemoveAll<IDatabaseHealthChecker>();
        builder.Services.RemoveAll<IAuthService>();
        builder.Services.RemoveAll<IJwtTokenService>();
        builder.Services.AddSingleton<ISavedEvidenceRepository, FakeSavedEvidenceRepository>();
        builder.Services.AddSingleton<IDatabaseHealthChecker>(new FakeDatabaseHealthChecker(databaseConnected));
        builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
        builder.Services.AddSingleton<IAuthService, InMemoryAuthService>();

        var app = builder.Build();
        app.UseNazarixApi();
        await app.StartAsync();
        return app;
    }

    private sealed class FakeDatabaseHealthChecker(bool isConnected) : IDatabaseHealthChecker
    {
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(isConnected);
    }

    private sealed class FakeSavedEvidenceRepository : ISavedEvidenceRepository
    {
        private readonly ConcurrentDictionary<Guid, SavedEvidence> _store = new();
        private long _versionCounter;

        public Task AddAsync(SavedEvidence evidence, CancellationToken cancellationToken = default)
        {
            var next = Interlocked.Increment(ref _versionCounter);
            evidence.SetRowVersion(BitConverter.GetBytes(next));
            _store[evidence.Id] = evidence;
            return Task.CompletedTask;
        }

        public Task<SavedEvidence?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.TryGetValue(id, out var item) ? item : null);

        public Task<IReadOnlyList<SavedEvidence>> GetAllByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SavedEvidence>>(
                _store.Values.Where(x => x.OwnerId == ownerId).OrderByDescending(x => x.SavedAtUtc).ToList());

        public Task<IReadOnlyList<SavedEvidence>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SavedEvidence>>(
                _store.Values.OrderByDescending(x => x.SavedAtUtc).ToList());

        public Task UpdateAsync(
            SavedEvidence evidence,
            byte[]? expectedRowVersion = null,
            CancellationToken cancellationToken = default)
        {
            lock (_store)
            {
                if (_store.TryGetValue(evidence.Id, out var current)
                    && expectedRowVersion is not null
                    && !current.RowVersion.AsSpan().SequenceEqual(expectedRowVersion))
                {
                    throw new ConcurrencyConflictException();
                }

                var next = Interlocked.Increment(ref _versionCounter);
                evidence.SetRowVersion(BitConverter.GetBytes(next));
                _store[evidence.Id] = evidence;
            }
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.TryRemove(id, out _));

        public Task<int> DeleteAllByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default)
        {
            var keys = _store.Values.Where(x => x.OwnerId == ownerId).Select(x => x.Id).ToList();
            var removed = 0;
            foreach (var key in keys)
            {
                if (_store.TryRemove(key, out _))
                    removed++;
            }
            return Task.FromResult(removed);
        }
    }

    private sealed class InMemoryAuthService(IJwtTokenService jwtTokenService) : IAuthService
    {
        private readonly PasswordHasher<ApplicationUser> _hasher = new();
        private readonly ConcurrentDictionary<string, (ApplicationUser User, string PasswordHash, List<string> Roles)> _users = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, RefreshToken> _tokens = new();

        public Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
        {
            var email = request.Email.Trim();
            if (_users.ContainsKey(email))
                return Task.FromResult(AuthResult.Failure("duplicate_email", "An account with this email already exists."));

            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                Email = email,
                UserName = email,
                DisplayName = request.DisplayName.Trim()
            };
            var hash = _hasher.HashPassword(user, request.Password);
            var roles = new List<string> { Roles.Consumer };

            if (!_users.TryAdd(email, (user, hash, roles)))
                return Task.FromResult(AuthResult.Failure("duplicate_email", "An account with this email already exists."));

            return Task.FromResult(AuthResult.Success(Issue(user, roles)));
        }

        public Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
        {
            if (!_users.TryGetValue(request.Email.Trim(), out var entry))
                return Task.FromResult(AuthResult.Failure("invalid_credentials", "Invalid email or password."));

            var verification = _hasher.VerifyHashedPassword(entry.User, entry.PasswordHash, request.Password);
            if (verification == PasswordVerificationResult.Failed)
                return Task.FromResult(AuthResult.Failure("invalid_credentials", "Invalid email or password."));

            return Task.FromResult(AuthResult.Success(Issue(entry.User, entry.Roles)));
        }

        public Task<AuthResult> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var hash = jwtTokenService.HashToken(request.RefreshToken);
            if (!_tokens.TryGetValue(hash, out var existing))
                return Task.FromResult(AuthResult.Failure("invalid_refresh_token", "Refresh token is invalid."));

            if (existing.RevokedAtUtc is not null)
            {
                foreach (var t in _tokens.Values.Where(x => x.UserId == existing.UserId && x.RevokedAtUtc is null))
                {
                    t.RevokedAtUtc = now;
                }
                return Task.FromResult(AuthResult.Failure("revoked_refresh_token", "Refresh token has already been revoked."));
            }

            if (existing.IsExpired(now))
                return Task.FromResult(AuthResult.Failure("expired_refresh_token", "Refresh token has expired."));

            var entry = _users.Values.FirstOrDefault(u => u.User.Id == existing.UserId);
            if (entry.User is null)
                return Task.FromResult(AuthResult.Failure("invalid_refresh_token", "User not found."));

            existing.RevokedAtUtc = now;
            return Task.FromResult(AuthResult.Success(Issue(entry.User, entry.Roles)));
        }

        public Task<bool> LogoutAsync(Guid userId, LogoutRequest request, CancellationToken cancellationToken = default)
        {
            var hash = jwtTokenService.HashToken(request.RefreshToken);
            if (_tokens.TryGetValue(hash, out var token) && token.UserId == userId)
            {
                token.RevokedAtUtc = DateTime.UtcNow;
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }

        public Task<UserProfileDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var entry = _users.Values.FirstOrDefault(u => u.User.Id == userId);
            return Task.FromResult(
                entry.User is null
                    ? null
                    : new UserProfileDto(entry.User.Id, entry.User.Email ?? "", entry.User.DisplayName, entry.Roles));
        }

        private AuthResponse Issue(ApplicationUser user, IReadOnlyList<string> roles)
        {
            var (access, accessExp) = jwtTokenService.GenerateAccessToken(user, roles);
            var (rawRefresh, refreshHash, refreshExp) = jwtTokenService.GenerateRefreshToken();
            _tokens[refreshHash] = new RefreshToken
            {
                UserId = user.Id,
                TokenHash = refreshHash,
                ExpiresAtUtc = refreshExp
            };

            return new AuthResponse(
                access,
                accessExp,
                rawRefresh,
                refreshExp,
                new UserProfileDto(user.Id, user.Email ?? "", user.DisplayName, roles));
        }
    }
}
