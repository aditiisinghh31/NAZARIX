using System.ComponentModel.DataAnnotations;

namespace Nazarix.Application.DTOs;

public sealed class AnalyzePriceRequest
{
    [Required]
    [Range(0, 1_000_000_000)]
    public decimal OriginalPrice { get; set; }

    [Required]
    [Range(0, 1_000_000_000)]
    public decimal FinalPrice { get; set; }
}

public sealed record PriceAnalysisResponse(
    decimal OriginalPrice,
    decimal FinalPrice,
    decimal Difference,
    decimal PercentageChange,
    bool PriceIncreased,
    string Message);

public sealed class WhatIfPriceSimulationRequest
{
    [Required]
    [Range(0, 1_000_000_000)]
    public decimal AdvertisedPrice { get; set; }

    [Range(0, 1_000_000_000)]
    public decimal ShippingFee { get; set; }

    [Range(0, 1_000_000_000)]
    public decimal ConvenienceOrHandlingFee { get; set; }

    [Range(0, 1_000_000_000)]
    public decimal TaxAmount { get; set; }

    [Range(0, 1_000_000_000)]
    public decimal OptionalAddOnsTotal { get; set; }

    [Range(0, 1_000_000_000)]
    public decimal MonthlySubscriptionFee { get; set; }

    [Range(1, 60)]
    public int SubscriptionMonths { get; set; } = 12;

    public bool RemoveOptionalAddOns { get; set; } = true;
    public bool AvoidRecurringRenewal { get; set; } = true;
}

public sealed record WhatIfPriceSimulationResponse(
    decimal AdvertisedPrice,
    decimal ImmediateCheckoutTotal,
    decimal HiddenAndOptionalFeesTotal,
    decimal HiddenFeePercentageOfAdvertised,
    decimal ProjectedTotalWithSubscription,
    decimal WhatIfAdjustedTotal,
    decimal PotentialSavings,
    IReadOnlyList<string> BreakdownNotes);
