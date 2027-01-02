using CarLoan.Domain.Models;
using CarLoan.Domain.Schedules;

namespace CarLoan.Domain.Providers;

public sealed class RateTable(IReadOnlyList<RateTier> tiers)
{
    private readonly IReadOnlyList<RateTier> _tiers = Bands.ValidateAndSort(tiers, UpperBound, nameof(tiers));

    /// <summary>
    /// Finds the interest rate for the share of the price being borrowed. Borrowing more than the lender
    /// finances has no rate.
    /// </summary>
    public decimal? GetRate(decimal financingRatio) => Bands.Covering(_tiers, UpperBound, financingRatio)?.InterestRate;

    /// <summary>
    /// Gives the range of financing the lender has rates for when a loan is outside it, which becomes the
    /// buyer's explanation for a missing payment.
    /// </summary>
    public PricingGap? FindGap(decimal financingRatio) =>
        GetRate(financingRatio) is null
            ? new PricingGap(PricingGapCode.InterestRate, 0m, UpperBound(_tiers[^1]))
            : null;

    /// <summary>
    /// Marks where a rate tier ends, which lets interest rates share their band lookup with the fee
    /// schedule.
    /// </summary>
    private static decimal UpperBound(RateTier tier) => tier.MaximumFinancingRatio;
}
