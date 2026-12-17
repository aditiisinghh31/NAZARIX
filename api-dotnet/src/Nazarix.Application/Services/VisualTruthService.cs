using System.Buffers.Binary;
using System.Security.Cryptography;
using Nazarix.Application.Abstractions;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;

namespace Nazarix.Application.Services;

public interface IVisualTruthService
{
    VisualTruthAnalysisResponse Analyze(VisualTruthAnalyzeInput input);

    Task<VisualTruthAnalysisResponse> AnalyzeAsync(
        VisualTruthAnalyzeInput input,
        CancellationToken cancellationToken = default);
}

public sealed class VisualTruthService(IOcrProvider? ocrProvider = null) : IVisualTruthService
{
    public const int MaxFileSizeBytes = 5 * 1024 * 1024;
    public const int MaxPromotionalTextLength = 5000;

    public VisualTruthAnalysisResponse Analyze(VisualTruthAnalyzeInput input)
        => AnalyzeCore(input, new OcrExtractionResult(
            Available: false,
            ExtractedText: string.Empty,
            EngineNote: "Not available on this host: no OCR engine or external vision AI model is connected, so text inside screenshots is not auto-extracted and image manipulation cannot be inferred automatically."));

    public async Task<VisualTruthAnalysisResponse> AnalyzeAsync(
        VisualTruthAnalyzeInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ValidateInputEnvelope(input);

        var (format, expectedMime, _, _, _) = InspectBinaryHeader(input.Content);
        if (format is null)
        {
            throw new DomainValidationException("Unsupported or invalid image signature. Upload a valid PNG, JPEG, or WEBP image.");
        }

        if (!IsDeclaredContentTypeCompatible(input.ContentType, expectedMime))
        {
            throw new DomainValidationException($"Declared content type '{input.ContentType}' does not match detected {format} binary signature.");
        }

        var ocr = ocrProvider is null
            ? new OcrExtractionResult(
                Available: false,
                ExtractedText: string.Empty,
                EngineNote: "Not available on this host: no OCR engine or external vision AI model is connected, so text inside screenshots is not auto-extracted and image manipulation cannot be inferred automatically.")
            : await ocrProvider.ExtractTextAsync(input.Content, format, cancellationToken);

        return AnalyzeCore(input, ocr);
    }

    private static VisualTruthAnalysisResponse AnalyzeCore(
        VisualTruthAnalyzeInput input,
        OcrExtractionResult ocr)
    {
        ArgumentNullException.ThrowIfNull(input);
        ValidateInputEnvelope(input);

        var (format, expectedMime, width, height, hasMetadata) = InspectBinaryHeader(input.Content);
        if (format is null)
        {
            throw new DomainValidationException("Unsupported or invalid image signature. Upload a valid PNG, JPEG, or WEBP image.");
        }

        if (!IsDeclaredContentTypeCompatible(input.ContentType, expectedMime))
        {
            throw new DomainValidationException($"Declared content type '{input.ContentType}' does not match detected {format} binary signature.");
        }

        var sha256 = Convert.ToHexStringLower(SHA256.HashData(input.Content));
        var safeFileName = Path.GetFileName(string.IsNullOrWhiteSpace(input.FileName) ? "evidence-upload" : input.FileName.Trim());
        var normalizedCaption = input.PromotionalText?.Trim() ?? string.Empty;
        var extractedOcrText = ocr.Available && !string.IsNullOrWhiteSpace(ocr.ExtractedText)
            ? ocr.ExtractedText.Trim()
            : null;

        var combinedText = string.IsNullOrWhiteSpace(extractedOcrText)
            ? normalizedCaption
            : string.IsNullOrWhiteSpace(normalizedCaption)
                ? extractedOcrText
                : $"{normalizedCaption}\n{extractedOcrText}";

        var findings = DarkPatternRuleEngine.Analyze(combinedText);

        var notes = new List<string>
        {
            $"Validated {format} binary signature ({input.Content.Length:N0} bytes) with SHA-256 {sha256[..12]}...",
            hasMetadata
                ? "Embedded metadata markers (EXIF/XMP/tEXt/COM) are present in the image container."
                : "No embedded EXIF/XMP/tEXt metadata chunks were detected (common for stripped web downloads or browser screenshots)."
        };

        var resolutionAssessment = AssessResolution(width, height);
        notes.Add(resolutionAssessment);

        if (ocr.Available)
        {
            notes.Add(extractedOcrText is null
                ? "Tesseract OCR ran on the screenshot but detected no readable promotional text."
                : $"Tesseract OCR extracted {extractedOcrText.Length} character(s) from the screenshot for pattern evaluation.");
        }

        if (string.IsNullOrEmpty(combinedText))
        {
            notes.Add(ocr.Available
                ? "No promotional claim text was provided or extracted from the image."
                : "No promotional claim text was provided. Automated OCR is disabled, so enter visible banner or checkout copy manually to run dark-pattern rule checks.");
        }
        else if (findings.Count == 0)
        {
            notes.Add("Submitted or extracted promotional claim text matched zero deterministic dark-pattern rules.");
        }
        else
        {
            notes.Add($"Deterministic claim analysis flagged {findings.Count} potential signal(s) available to save into Evidence Studio.");
        }

        var capabilities = BuildCapabilities(ocr);
        var disclaimer = ocr.Available
            ? "Visual Truth Lens verifies binary file integrity, runs self-hosted Tesseract OCR (English/Hindi), and inspects text with deterministic rules. Pixel-level tampering forensics remain disabled."
            : "Visual Truth Lens verifies binary file integrity and inspects user-submitted text. Automated OCR and vision AI pixel forensics are not enabled.";

        return new VisualTruthAnalysisResponse(
            Validated: true,
            Image: new VisualTruthImageMetadataDto(
                FileName: safeFileName,
                DetectedFormat: format,
                ContentType: expectedMime,
                FileSizeBytes: input.Content.Length,
                Sha256: sha256,
                Width: width,
                Height: height,
                HasEmbeddedMetadata: hasMetadata,
                ResolutionAssessment: resolutionAssessment),
            Findings: findings,
            WorkflowNotes: notes,
            Capabilities: capabilities,
            Disclaimer: disclaimer,
            ExtractedOcrText: extractedOcrText);
    }

    private static IReadOnlyList<AnalysisCapabilityDto> BuildCapabilities(OcrExtractionResult ocr) =>
    [
        new(
            "Binary signature & container validation",
            true,
            "Verifies PNG, JPEG, and WEBP magic-byte headers, MIME compatibility, 5 MB upload ceiling, and non-empty image payloads."),
        new(
            "Cryptographic SHA-256 & header inspection",
            true,
            "Computes SHA-256 evidence digest, parses binary image width/height headers, and detects embedded EXIF/XMP/tEXt metadata chunks."),
        new(
            "Deterministic promotional claim rule matching",
            true,
            "Runs NAZARIX regex rules against extracted OCR text and user-submitted promotional captions, mapping matches to Evidence Studio records."),
        new(
            ocr.Available ? "Self-hosted Tesseract OCR (English & Hindi)" : "Automated OCR & vision AI pixel forensics",
            ocr.Available,
            ocr.EngineNote),
        new(
            "Vision AI pixel-tampering forensics",
            false,
            "Not enabled: NAZARIX does not infer Photoshop/AI image tampering without dedicated forensic tooling.")
    ];

    private static void ValidateInputEnvelope(VisualTruthAnalyzeInput input)
    {
        if (input.Content is null || input.Content.Length == 0)
        {
            throw new DomainValidationException("An image file with non-empty content is required.");
        }

        if (input.Content.Length > MaxFileSizeBytes)
        {
            throw new DomainValidationException("Image file size must not exceed 5 MB.");
        }

        if (!string.IsNullOrWhiteSpace(input.PageUrl) && !IsValidHttpUrl(input.PageUrl.Trim()))
        {
            throw new DomainValidationException("Page URL must be a valid http:// or https:// address.");
        }

        if (!string.IsNullOrWhiteSpace(input.PromotionalText) && input.PromotionalText.Length > MaxPromotionalTextLength)
        {
            throw new DomainValidationException($"Promotional text must not exceed {MaxPromotionalTextLength} characters.");
        }
    }

    private static bool IsValidHttpUrl(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
           && string.IsNullOrEmpty(uri.UserInfo);

    private static bool IsDeclaredContentTypeCompatible(string? contentType, string expectedMime)
    {
        if (string.IsNullOrWhiteSpace(contentType) || string.Equals(contentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var normalized = contentType.Trim().ToLowerInvariant();
        if (normalized == "image/jpg")
        {
            normalized = "image/jpeg";
        }

        return string.Equals(normalized, expectedMime, StringComparison.OrdinalIgnoreCase);
    }

    private static string AssessResolution(int? width, int? height)
    {
        if (!width.HasValue || !height.HasValue)
        {
            return "Binary dimensions could not be parsed cleanly from the image header.";
        }

        if (width.Value < 320 || height.Value < 120)
        {
            return $"Low visual resolution ({width}x{height} px): fine print or fee disclosures may be difficult to verify.";
        }

        return $"Captured dimensions: {width}x{height} px (suitable for human visual review).";
    }

    private static (string? Format, string Mime, int? Width, int? Height, bool HasMetadata) InspectBinaryHeader(byte[] bytes)
    {
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (bytes.Length >= 24 &&
            bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
            bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            var width = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16, 4));
            var height = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20, 4));
            var hasMetadata = ContainsPngMetadataChunk(bytes);
            return ("PNG", "image/png", width > 0 ? width : null, height > 0 ? height : null, hasMetadata);
        }

        // JPEG: FF D8 FF
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            var (w, h, hasMeta) = ParseJpegMetadata(bytes);
            return ("JPEG", "image/jpeg", w, h, hasMeta);
        }

        // WEBP: RIFF....WEBP
        if (bytes.Length >= 16 &&
            bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F' &&
            bytes[8] == (byte)'W' && bytes[9] == (byte)'E' && bytes[10] == (byte)'B' && bytes[11] == (byte)'P')
        {
            var (w, h, hasMeta) = ParseWebpMetadata(bytes);
            return ("WEBP", "image/webp", w, h, hasMeta);
        }

        return (null, string.Empty, null, null, false);
    }

    private static bool ContainsPngMetadataChunk(byte[] bytes)
    {
        var offset = 8;
        while (offset + 12 <= bytes.Length)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset, 4));
            var chunkType = System.Text.Encoding.ASCII.GetString(bytes, offset + 4, 4);
            if (chunkType is "eXIf" or "tEXt" or "iTXt" or "zTXt")
            {
                return true;
            }

            if (chunkType == "IEND")
            {
                break;
            }

            var step = 12L + length;
            if (step > int.MaxValue || offset + step > bytes.Length)
            {
                break;
            }

            offset += (int)step;
        }

        return false;
    }

    private static (int? Width, int? Height, bool HasMetadata) ParseJpegMetadata(byte[] bytes)
    {
        int? width = null;
        int? height = null;
        var hasMetadata = false;
        var offset = 2;

        while (offset + 4 <= bytes.Length)
        {
            if (bytes[offset] != 0xFF)
            {
                offset++;
                continue;
            }

            while (offset < bytes.Length && bytes[offset] == 0xFF)
            {
                offset++;
            }

            if (offset >= bytes.Length)
            {
                break;
            }

            var marker = bytes[offset++];
            if (marker == 0xD9 || marker == 0xDA)
            {
                break;
            }

            if (marker is >= 0xD0 and <= 0xD7 or 0x01 or 0x00)
            {
                continue;
            }

            if (offset + 2 > bytes.Length)
            {
                break;
            }

            var segmentLength = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset, 2));
            if (segmentLength < 2 || offset + segmentLength > bytes.Length)
            {
                break;
            }

            if (marker is 0xE1 or 0xED or 0xFE)
            {
                hasMetadata = true;
            }

            var isSof = marker is >= 0xC0 and <= 0xC3 or >= 0xC5 and <= 0xC7 or >= 0xC9 and <= 0xCB or >= 0xCD and <= 0xCF;
            if (isSof && width is null && segmentLength >= 7)
            {
                height = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset + 3, 2));
                width = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(offset + 5, 2));
            }

            offset += segmentLength;
        }

        return (width, height, hasMetadata);
    }

    private static (int? Width, int? Height, bool HasMetadata) ParseWebpMetadata(byte[] bytes)
    {
        int? width = null;
        int? height = null;
        var hasMetadata = false;
        var offset = 12;

        while (offset + 8 <= bytes.Length)
        {
            var chunkId = System.Text.Encoding.ASCII.GetString(bytes, offset, 4);
            var chunkSize = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset + 4, 4));
            var payloadOffset = offset + 8;

            if (chunkId is "EXIF" or "XMP ")
            {
                hasMetadata = true;
            }

            if (chunkId == "VP8 " && width is null && payloadOffset + 10 <= bytes.Length)
            {
                if (bytes[payloadOffset + 3] == 0x9D && bytes[payloadOffset + 4] == 0x01 && bytes[payloadOffset + 5] == 0x2A)
                {
                    width = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(payloadOffset + 6, 2)) & 0x3FFF;
                    height = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(payloadOffset + 8, 2)) & 0x3FFF;
                }
            }
            else if (chunkId == "VP8L" && width is null && payloadOffset + 5 <= bytes.Length && bytes[payloadOffset] == 0x2F)
            {
                var bits = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(payloadOffset + 1, 4));
                width = (int)(bits & 0x3FFF) + 1;
                height = (int)((bits >> 14) & 0x3FFF) + 1;
            }
            else if (chunkId == "VP8X" && width is null && payloadOffset + 10 <= bytes.Length)
            {
                width = 1 + (bytes[payloadOffset + 4] | (bytes[payloadOffset + 5] << 8) | (bytes[payloadOffset + 6] << 16));
                height = 1 + (bytes[payloadOffset + 7] | (bytes[payloadOffset + 8] << 8) | (bytes[payloadOffset + 9] << 16));
                if ((bytes[payloadOffset] & 0x0C) != 0)
                {
                    hasMetadata = true;
                }
            }

            var paddedSize = chunkSize + (chunkSize & 1);
            var step = 8L + paddedSize;
            if (step > int.MaxValue || offset + step > bytes.Length)
            {
                break;
            }

            offset += (int)step;
        }

        return (width, height, hasMetadata);
    }
}
