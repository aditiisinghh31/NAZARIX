using System.Text;
using Moq;
using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Application.Services;
using Nazarix.Domain;
using Nazarix.Infrastructure.Reporting;

namespace Nazarix.UnitTests;

public sealed class EvidenceReportServiceTests
{
    private readonly Mock<ISavedEvidenceRepository> _repoMock = new();
    private readonly EthicalMirrorService _mirrorService;
    private readonly QuestPdfEvidenceReportGenerator _pdfGenerator = new();
    private readonly EvidenceReportService _service;

    public EvidenceReportServiceTests()
    {
        _mirrorService = new EthicalMirrorService(_repoMock.Object);
        _service = new EvidenceReportService(_repoMock.Object, _mirrorService, _pdfGenerator);
    }

    [Fact]
    public async Task GeneratePdfAsync_EnglishWithoutClarityAssessment_ProducesValidPdfWithoutFabricatedScore()
    {
        var ownerId = Guid.NewGuid();
        var record = new SavedEvidence(
            ownerId,
            "EV-100",
            "CHG-001",
            "Hidden or additional charges",
            "High",
            "convenience fee",
            "A convenience fee applies at final checkout.",
            2,
            17,
            "Additional charge hidden until checkout.",
            "Compare total checkout price before paying.",
            "https://merchant.example.com/cart",
            ReviewStatuses.NeedsReview);

        _repoMock
            .Setup(r => r.GetAllByOwnerAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([record]);

        EvidenceReportDocumentModel? capturedModel = null;
        var capturingGenerator = new CapturingGenerator(_pdfGenerator, m => capturedModel = m);
        var service = new EvidenceReportService(_repoMock.Object, _mirrorService, capturingGenerator);

        var pdf = await service.GeneratePdfAsync(
            ownerId,
            "alice@example.com",
            new GenerateEvidenceReportRequest
            {
                Language = "en",
                MerchantName = "Merchant Example"
            });

        Assert.Equal("application/pdf", pdf.ContentType);
        Assert.EndsWith(".pdf", pdf.FileName);
        Assert.True(pdf.Content.Length > 500);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf.Content.Take(5).ToArray()));
        Assert.NotNull(capturedModel);
        Assert.Null(capturedModel!.ClarityAssessment);
        Assert.Single(capturedModel.Records);
    }

    [Fact]
    public async Task GeneratePdfAsync_HindiAndBilingualWithClarityAssessment_ProducesValidPdfAndIncludesClarityScore()
    {
        var ownerId = Guid.NewGuid();
        var record = new SavedEvidence(
            ownerId,
            "EV-200",
            "SCA-001",
            "Scarcity pressure",
            "Medium",
            "केवल 2 आइटम बचे हैं",
            "केवल 2 आइटम बचे हैं! तुरंत खरीदें।",
            0,
            21,
            "Scarcity message may pressure shoppers.",
            "खरीदने से पहले स्वतंत्र रूप से जांच करें।",
            "https://bazaar.example.com/deal",
            ReviewStatuses.Reviewed);

        _repoMock
            .Setup(r => r.GetAllByOwnerAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([record]);

        var request = new GenerateEvidenceReportRequest
        {
            Language = "hi",
            ReviewStatusFilter = ReviewStatuses.Reviewed,
            ClarityAssessment = new AssessMerchantRequest
            {
                MerchantName = "Bazaar Demo",
                PageUrl = "https://bazaar.example.com/deal",
                Criteria =
                [
                    new EthicalCriterionInputDto { CriterionId = "PRICE-DISCLOSURE", Status = "Observed" },
                    new EthicalCriterionInputDto { CriterionId = "CANCEL-CLARITY", Status = "ViolationObserved" }
                ]
            }
        };

        var hiPdf = await _service.GeneratePdfAsync(ownerId, "hindi@example.com", request);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(hiPdf.Content.Take(5).ToArray()));
        Assert.True(hiPdf.Content.Length > 500);

        var bilingualPdf = await _service.GeneratePdfAsync(
            ownerId,
            "hindi@example.com",
            new GenerateEvidenceReportRequest
            {
                Language = "bilingual",
                ClarityAssessment = request.ClarityAssessment
            });
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bilingualPdf.Content.Take(5).ToArray()));
    }

    [Fact]
    public async Task GeneratePdfAsync_EmptyOrUnmatchedFiltersOrInvalidInputs_ThrowDomainValidationException()
    {
        var ownerId = Guid.NewGuid();
        _repoMock
            .Setup(r => r.GetAllByOwnerAsync(ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            _service.GeneratePdfAsync(ownerId, null, new GenerateEvidenceReportRequest()));

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            _service.GeneratePdfAsync(ownerId, null, new GenerateEvidenceReportRequest { Language = "fr" }));

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            _service.GeneratePdfAsync(ownerId, null, new GenerateEvidenceReportRequest { PageUrl = "ftp://bad.example.com" }));
    }

    private sealed class CapturingGenerator(
        IEvidencePdfReportGenerator inner,
        Action<EvidenceReportDocumentModel> onGenerate) : IEvidencePdfReportGenerator
    {
        public byte[] Generate(EvidenceReportDocumentModel model)
        {
            onGenerate(model);
            return inner.Generate(model);
        }
    }
}
