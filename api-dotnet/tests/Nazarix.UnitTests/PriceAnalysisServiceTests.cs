using Nazarix.Application.DTOs;
using Nazarix.Application.Services;

namespace Nazarix.UnitTests;

public sealed class PriceAnalysisServiceTests
{
    private readonly PriceAnalysisService _service = new();

    [Fact]
    public void Analyze_PriceIncrease_ComputesPositiveDifferenceAndPercentage()
    {
        var result = _service.Analyze(new AnalyzePriceRequest
        {
            OriginalPrice = 1000m,
            FinalPrice = 1200m
        });

        Assert.True(result.PriceIncreased);
        Assert.Equal(200m, result.Difference);
        Assert.Equal(20m, result.PercentageChange);
        Assert.Equal("The final price is higher than the original price.", result.Message);
    }

    [Fact]
    public void Analyze_PriceDecreaseAndZeroOriginal_HandlesEdgeCasesSafely()
    {
        var discount = _service.Analyze(new AnalyzePriceRequest
        {
            OriginalPrice = 200m,
            FinalPrice = 150m
        });
        Assert.False(discount.PriceIncreased);
        Assert.Equal(-50m, discount.Difference);
        Assert.Equal(-25m, discount.PercentageChange);

        var zeroOriginal = _service.Analyze(new AnalyzePriceRequest
        {
            OriginalPrice = 0m,
            FinalPrice = 50m
        });
        Assert.True(zeroOriginal.PriceIncreased);
        Assert.Equal(0m, zeroOriginal.PercentageChange);
    }

    [Fact]
    public void SimulateWhatIf_ComputesImmediateTotalTcoAndSavings()
    {
        var sim = _service.SimulateWhatIf(new WhatIfPriceSimulationRequest
        {
            AdvertisedPrice = 1000m,
            ShippingFee = 50m,
            ConvenienceOrHandlingFee = 100m,
            TaxAmount = 150m,
            OptionalAddOnsTotal = 200m,
            MonthlySubscriptionFee = 100m,
            SubscriptionMonths = 6,
            RemoveOptionalAddOns = true,
            AvoidRecurringRenewal = true
        });

        Assert.Equal(1500m, sim.ImmediateCheckoutTotal);
        Assert.Equal(350m, sim.HiddenAndOptionalFeesTotal);
        Assert.Equal(35m, sim.HiddenFeePercentageOfAdvertised);
        Assert.Equal(2100m, sim.ProjectedTotalWithSubscription);
        Assert.Equal(800m, sim.PotentialSavings);
        Assert.Equal(1300m, sim.WhatIfAdjustedTotal);
    }
}
