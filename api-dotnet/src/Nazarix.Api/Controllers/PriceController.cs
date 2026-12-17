using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nazarix.Application.DTOs;
using Nazarix.Application.Services;

namespace Nazarix.Api.Controllers;

[ApiController]
[AllowAnonymous]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/price")]
[Route("api/price")]
public sealed class PriceController(
    IPriceAnalysisService priceAnalysisService,
    ILogger<PriceController> logger) : ControllerBase
{
    [HttpPost("analyze")]
    [ProducesResponseType<PriceAnalysisResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public ActionResult<PriceAnalysisResponse> Analyze(
        [FromBody] AnalyzePriceRequest request)
    {
        var result = priceAnalysisService.Analyze(request);
        logger.LogInformation(
            "Price analysis completed (Increased: {PriceIncreased}, Difference: {Difference})",
            result.PriceIncreased,
            result.Difference);

        return Ok(result);
    }

    [HttpPost("simulate")]
    [ProducesResponseType<WhatIfPriceSimulationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public ActionResult<WhatIfPriceSimulationResponse> SimulateWhatIf(
        [FromBody] WhatIfPriceSimulationRequest request)
    {
        var result = priceAnalysisService.SimulateWhatIf(request);
        logger.LogInformation(
            "What-if price simulation completed (ImmediateTotal: {ImmediateTotal}, PotentialSavings: {Savings})",
            result.ImmediateCheckoutTotal,
            result.PotentialSavings);

        return Ok(result);
    }
}
