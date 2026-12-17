using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Nazarix.Application.DTOs;

namespace Nazarix.IntegrationTests;

[Collection("SerialIntegration")]
public sealed class ModulesIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static byte[] MinimalPngBytes()
    {
        var bytes = new byte[33];
        byte[] sig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Array.Copy(sig, bytes, sig.Length);
        bytes[11] = 13;
        bytes[12] = (byte)'I';
        bytes[13] = (byte)'H';
        bytes[14] = (byte)'D';
        bytes[15] = (byte)'R';
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(16, 4), 640);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20, 4), 360);
        bytes[24] = 8;
        bytes[25] = 6;
        return bytes;
    }

    [Fact]
    public async Task VisualTruth_EthicalMirror_And_ConsumerGuardian_EndpointsWorkWithAuthAndIsolation()
    {
        await using var factory = new NazarixWebApplicationFactory();
        using var guestClient = factory.CreateClient();
        using var ownerClient = factory.CreateClient();
        using var otherClient = factory.CreateClient();

        // Health endpoint works and emits OWASP security headers
        var healthRes = await guestClient.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, healthRes.StatusCode);
        Assert.Equal("nosniff", healthRes.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", healthRes.Headers.GetValues("X-Frame-Options").Single());

        // 1. Visual Truth Lens: valid PNG upload + claim text returns inspected metadata & findings
        using var multipart = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(MinimalPngBytes());
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        multipart.Add(fileContent, "image", "banner.png");
        multipart.Add(new StringContent("https://shop.example.com/offer"), "pageUrl");
        multipart.Add(new StringContent("Hurry! Limited time countdown timer."), "promotionalText");

        var visualRes = await guestClient.PostAsync("/api/v1/visual-truth/analyze", multipart);
        Assert.Equal(HttpStatusCode.OK, visualRes.StatusCode);
        var visualPayload = await visualRes.Content.ReadFromJsonAsync<VisualTruthAnalysisResponse>(JsonOptions);
        Assert.NotNull(visualPayload);
        Assert.Equal("PNG", visualPayload.Image.DetectedFormat);
        Assert.Equal(640, visualPayload.Image.Width);
        Assert.NotEmpty(visualPayload.Findings);

        // Invalid non-image upload returns 400
        using var invalidMultipart = new MultipartFormDataContent();
        var badContent = new ByteArrayContent("not-png"u8.ToArray());
        badContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        invalidMultipart.Add(badContent, "image", "bad.png");
        var badRes = await guestClient.PostAsync("/api/v1/visual-truth/analyze", invalidMultipart);
        Assert.Equal(HttpStatusCode.BadRequest, badRes.StatusCode);

        // 2. Ethical Mirror: criteria list + assessment + owner evidence isolation
        var criteriaRes = await guestClient.GetAsync("/api/v1/ethical-mirror/criteria");
        Assert.Equal(HttpStatusCode.OK, criteriaRes.StatusCode);
        var criteria = await criteriaRes.Content.ReadFromJsonAsync<List<EthicalCriterionDefinitionDto>>(JsonOptions);
        Assert.NotNull(criteria);
        Assert.Equal(6, criteria.Count);

        // Consumer Guardian requires authentication
        var unauthGuardian = await guestClient.GetAsync("/api/v1/guardian/summary");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthGuardian.StatusCode);

        // Register Owner A & create 1 saved finding for shop.example.com
        var regA = await ownerClient.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "guardian-a@example.com",
            Password = "Strong!Password1",
            DisplayName = "Guardian A"
        });
        var authA = await regA.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(authA);
        ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authA.AccessToken);

        var createRes = await ownerClient.PostAsJsonAsync("/api/v1/evidence", new CreateSavedEvidenceRequest
        {
            EvidenceId = "VTL-001",
            RuleId = "SUB-001",
            Category = "Subscription or continuity",
            Severity = "High",
            Evidence = "auto-renews",
            Context = "Subscription auto-renews monthly.",
            SourceStart = 12,
            SourceEnd = 23,
            Explanation = "Recurring billing disclosure.",
            Recommendation = "Verify cancellation before subscribing.",
            PageUrl = "https://shop.example.com/offer"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        // Ethical Mirror cross-references Owner A's shop.example.com finding
        var mirrorRes = await ownerClient.PostAsJsonAsync("/api/v1/ethical-mirror/assess", new AssessMerchantRequest
        {
            MerchantName = "Shop Example",
            PageUrl = "https://shop.example.com/checkout",
            Criteria = criteria.Select(c => new EthicalCriterionInputDto
            {
                CriterionId = c.CriterionId,
                Status = "Observed"
            }).ToList()
        });
        Assert.Equal(HttpStatusCode.OK, mirrorRes.StatusCode);
        var mirrorPayload = await mirrorRes.Content.ReadFromJsonAsync<EthicalMirrorAssessmentResponse>(JsonOptions);
        Assert.NotNull(mirrorPayload);
        Assert.Equal(1, mirrorPayload.LinkedEvidenceCount);
        Assert.Equal(95, mirrorPayload.DecisionClarityScore);

        // Guardian summary for Owner A sees her 1 finding
        var guardianA = await ownerClient.GetAsync("/api/v1/guardian/summary");
        Assert.Equal(HttpStatusCode.OK, guardianA.StatusCode);
        var summaryA = await guardianA.Content.ReadFromJsonAsync<ConsumerGuardianSummaryResponse>(JsonOptions);
        Assert.NotNull(summaryA);
        Assert.Equal("Elevated Attention", summaryA.RiskPosture);
        Assert.Single(summaryA.History);

        // Owner A exports authenticated PDF report with evaluated Decision Clarity Score
        var pdfRes = await ownerClient.PostAsJsonAsync("/api/v1/evidence/report/pdf", new GenerateEvidenceReportRequest
        {
            Language = "bilingual",
            ClarityAssessment = new AssessMerchantRequest
            {
                MerchantName = "Shop Example",
                PageUrl = "https://shop.example.com/checkout",
                Criteria = criteria.Select(c => new EthicalCriterionInputDto
                {
                    CriterionId = c.CriterionId,
                    Status = "Observed"
                }).ToList()
            }
        });
        Assert.Equal(HttpStatusCode.OK, pdfRes.StatusCode);
        Assert.Equal("application/pdf", pdfRes.Content.Headers.ContentType?.MediaType);
        var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync();
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString(pdfBytes.Take(5).ToArray()));

        // Owner B sees 0 isolated findings and cannot generate Owner A's evidence report
        var regB = await otherClient.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = "guardian-b@example.com",
            Password = "Strong!Password1",
            DisplayName = "Guardian B"
        });
        var authB = await regB.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(authB);
        otherClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authB.AccessToken);

        var guardianB = await otherClient.GetAsync("/api/v1/guardian/summary");
        Assert.Equal(HttpStatusCode.OK, guardianB.StatusCode);
        var summaryB = await guardianB.Content.ReadFromJsonAsync<ConsumerGuardianSummaryResponse>(JsonOptions);
        Assert.NotNull(summaryB);
        Assert.Equal(0, summaryB.TotalSavedFindings);
        Assert.Empty(summaryB.History);

        var ownerBPdf = await otherClient.PostAsJsonAsync("/api/v1/evidence/report/pdf", new GenerateEvidenceReportRequest
        {
            Language = "en"
        });
        Assert.Equal(HttpStatusCode.BadRequest, ownerBPdf.StatusCode);

        var unauthPdf = await guestClient.PostAsJsonAsync("/api/v1/evidence/report/pdf", new GenerateEvidenceReportRequest());
        Assert.Equal(HttpStatusCode.Unauthorized, unauthPdf.StatusCode);
    }
}
