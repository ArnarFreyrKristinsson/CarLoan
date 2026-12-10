using CarLoan.Domain.Models;
using CarLoan.Domain.Schedules;

namespace CarLoan.Domain.Providers;

public sealed class RateTable(IReadOnlyList<RateTier> tiers)
{
    private readonly IReadOnlyList<RateTier> _tiers = Bands.ValidateAndSort(tiers, UpperBound, nameof(tiers));

    public decimal? GetRate(decimal financingRatio) => Bands.Covering(_tiers, UpperBound, financingRatio)?.InterestRate;

    public PricingGap? FindGap(decimal financingRatio) =>
        GetRate(financingRatio) is null
            ? new PricingGap(PricingGapCode.InterestRate, 0m, UpperBound(_tiers[^1]))
            : null;

    private static decimal UpperBound(RateTier tier) => tier.MaximumFinancingRatio;
}
