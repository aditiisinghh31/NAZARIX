namespace Nazarix.Application.Abstractions;

public sealed record OcrExtractionResult(
    bool Available,
    string ExtractedText,
    string EngineNote);

public interface IOcrProvider
{
    Task<OcrExtractionResult> ExtractTextAsync(
        byte[] imageBytes,
        string detectedFormat,
        CancellationToken cancellationToken = default);
}
