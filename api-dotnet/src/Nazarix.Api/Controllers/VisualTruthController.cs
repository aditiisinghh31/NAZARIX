using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nazarix.Application.DTOs;
using Nazarix.Application.Exceptions;
using Nazarix.Application.Services;

namespace Nazarix.Api.Controllers;

[ApiController]
[AllowAnonymous]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/visual-truth")]
[Route("api/visual-truth")]
public sealed class VisualTruthController(
    IVisualTruthService visualTruthService,
    ILogger<VisualTruthController> logger) : ControllerBase
{
    [HttpPost("analyze")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5_500_000)]
    [ProducesResponseType<VisualTruthAnalysisResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<VisualTruthAnalysisResponse>> Analyze(
        IFormFile? image,
        [FromForm] string? pageUrl,
        [FromForm] string? promotionalText,
        CancellationToken cancellationToken)
    {
        if (image is null || image.Length == 0)
        {
            return Problem(
                title: "Image required",
                detail: "Upload a non-empty PNG, JPEG, or WEBP image file.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (image.Length > VisualTruthService.MaxFileSizeBytes)
        {
            return Problem(
                title: "Image too large",
                detail: "Image file size must not exceed 5 MB.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        byte[] bytes;
        await using (var stream = new MemoryStream((int)image.Length))
        {
            await image.CopyToAsync(stream, cancellationToken);
            bytes = stream.ToArray();
        }

        try
        {
            var result = await visualTruthService.AnalyzeAsync(
                new VisualTruthAnalyzeInput(
                    FileName: image.FileName,
                    ContentType: image.ContentType,
                    Content: bytes,
                    PageUrl: pageUrl,
                    PromotionalText: promotionalText),
                cancellationToken);

            logger.LogInformation(
                "Visual truth analysis completed ({Format}, {Bytes} bytes, Findings: {FindingsCount}, Sha256Prefix: {ShaPrefix})",
                result.Image.DetectedFormat,
                result.Image.FileSizeBytes,
                result.Findings.Count,
                result.Image.Sha256[..12]);

            return Ok(result);
        }
        catch (DomainValidationException ex)
        {
            logger.LogWarning("Visual truth upload rejected: {Reason}", ex.Message);
            return Problem(
                title: "Invalid visual evidence upload",
                detail: ex.Message,
                statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
