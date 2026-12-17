using Nazarix.Application.DTOs;

namespace Nazarix.Application.Services;

public interface IPriceAnalysisService
{
    PriceAnalysisResponse Analyze(AnalyzePriceRequest request);
    WhatIfPriceSimulationResponse SimulateWhatIf(WhatIfPriceSimulationRequest request);
}

public sealed class PriceAnalysisService : IPriceAnalysisService
{
    public PriceAnalysisResponse Analyze(AnalyzePriceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var difference = Math.Round(
            request.FinalPrice - request.OriginalPrice,
            2,
            MidpointRounding.AwayFromZero);

        var percentageChange = request.OriginalPrice > 0m
            ? Math.Round(
                (difference / request.OriginalPrice) * 100m,
                2,
                MidpointRounding.AwayFromZero)
            : 0m;

        var priceIncreased = difference > 0m;
        var message = priceIncreased
            ? "The final price is higher than the original price."
            : difference < 0m
                ? "The final price is lower than the original price."
                : "No price increase detected.";

        return new PriceAnalysisResponse(
            request.OriginalPrice,
            request.FinalPrice,
            difference,
            percentageChange,
            priceIncreased,
            message);
    }

    public WhatIfPriceSimulationResponse SimulateWhatIf(WhatIfPriceSimulationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var hiddenAndOptional = Math.Round(
            request.ShippingFee + request.ConvenienceOrHandlingFee + request.OptionalAddOnsTotal,
            2,
            MidpointRounding.AwayFromZero);

        var immediateTotal = Math.Round(
            request.AdvertisedPrice + hiddenAndOptional + request.TaxAmount,
            2,
            MidpointRounding.AwayFromZero);

        var feePercent = request.AdvertisedPrice > 0m
            ? Math.Round((hiddenAndOptional / request.AdvertisedPrice) * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var recurringTotal = Math.Round(
            request.MonthlySubscriptionFee * request.SubscriptionMonths,
            2,
            MidpointRounding.AwayFromZero);

        var projectedWithSubscription = Math.Round(
            immediateTotal + recurringTotal,
            2,
            MidpointRounding.AwayFromZero);

        var savings = 0m;
        if (request.RemoveOptionalAddOns)
        {
            savings += request.OptionalAddOnsTotal;
        }
        if (request.AvoidRecurringRenewal)
        {
            savings += recurringTotal;
        }
        savings = Math.Round(savings, 2, MidpointRounding.AwayFromZero);

        var whatIfTotal = Math.Round(
            Math.Max(0m, projectedWithSubscription - savings),
            2,
            MidpointRounding.AwayFromZero);

        var notes = new List<string>
        {
            $"Immediate checkout total adds {hiddenAndOptional:F2} in shipping, service/convenience, and optional add-on charges plus {request.TaxAmount:F2} in taxes.",
        };

        if (request.MonthlySubscriptionFee > 0m)
        {
            notes.Add(
                $"Recurring charges of {request.MonthlySubscriptionFee:F2}/month over {request.SubscriptionMonths} month(s) add {recurringTotal:F2} to true ownership cost.");
        }

        if (savings > 0m)
        {
            notes.Add($"Deselecting optional add-ons and/or cancelling auto-renewal saves {savings:F2}.");
        }

        return new WhatIfPriceSimulationResponse(
            AdvertisedPrice: Math.Round(request.AdvertisedPrice, 2, MidpointRounding.AwayFromZero),
            ImmediateCheckoutTotal: immediateTotal,
            HiddenAndOptionalFeesTotal: hiddenAndOptional,
            HiddenFeePercentageOfAdvertised: feePercent,
            ProjectedTotalWithSubscription: projectedWithSubscription,
            WhatIfAdjustedTotal: whatIfTotal,
            PotentialSavings: savings,
            BreakdownNotes: notes);
    }
}
