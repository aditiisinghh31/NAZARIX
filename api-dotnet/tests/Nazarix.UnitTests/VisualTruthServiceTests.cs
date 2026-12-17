using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Application.Services;

namespace Nazarix.UnitTests;

public sealed class VisualTruthServiceTests
{
    private readonly VisualTruthService _service = new();

    private static byte[] CreateMinimalPng(int width, int height)
    {
        var bytes = new byte[33];
        // PNG signature
        byte[] sig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Array.Copy(sig, bytes, sig.Length);
        // IHDR chunk length (13) + type
        bytes[11] = 13;
        bytes[12] = (byte)'I';
        bytes[13] = (byte)'H';
        bytes[14] = (byte)'D';
        bytes[15] = (byte)'R';
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(16, 4), (uint)width);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(20, 4), (uint)height);
        bytes[24] = 8; // bit depth
        bytes[25] = 6; // RGBA
        return bytes;
    }

    [Fact]
    public void Analyze_ValidPngWithPromotionalClaim_ExtractsMetadataAndMatchesSignals()
    {
        var pngBytes = CreateMinimalPng(800, 450);

        var result = _service.Analyze(new VisualTruthAnalyzeInput(
            FileName: "promo.png",
            ContentType: "image/png",
            Content: pngBytes,
            PageUrl: "https://shop.example.com/deal",
            PromotionalText: "Only 2 items left! Buy now or a convenience fee applies at checkout."));

        Assert.True(result.Validated);
        Assert.Equal("PNG", result.Image.DetectedFormat);
        Assert.Equal(800, result.Image.Width);
        Assert.Equal(450, result.Image.Height);
        Assert.Equal(64, result.Image.Sha256.Length);
        Assert.Contains(result.Findings, f => f.RuleId == "SCA-001");
        Assert.Contains(result.Findings, f => f.RuleId == "CHG-001");
        Assert.Contains(result.Capabilities, c => !c.Available && c.Capability.Contains("OCR", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Analyze_ValidPngWithoutPromotionalText_ReturnsZeroFabricatedFindings()
    {
        var result = _service.Analyze(new VisualTruthAnalyzeInput(
            FileName: "clean.png",
            ContentType: "image/png",
            Content: CreateMinimalPng(400, 200)));

        Assert.True(result.Validated);
        Assert.Empty(result.Findings);
        Assert.Contains(result.WorkflowNotes, n => n.Contains("OCR is disabled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Analyze_FakeHeaderOrContentTypeMismatch_ThrowsDomainValidationException()
    {
        byte[] notAnImage = "fake-image-payload"u8.ToArray();
        Assert.Throws<DomainValidationException>(() => _service.Analyze(
            new VisualTruthAnalyzeInput("bad.png", "image/png", notAnImage)));

        Assert.Throws<DomainValidationException>(() => _service.Analyze(
            new VisualTruthAnalyzeInput("mismatch.png", "image/jpeg", CreateMinimalPng(400, 200))));
    }
}
