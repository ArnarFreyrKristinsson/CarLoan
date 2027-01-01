using CarLoan.Domain.Guards;
using CarLoan.Domain.Schedules;

namespace CarLoan.Domain.Fees;

public sealed record OriginationFeeSettings(
    IReadOnlyList<FeeTier> Tiers,
    decimal MinimumFee,
    decimal GreenFeeDiscountPercentage,
    decimal PlugInHybridRateDiscount,
    int MinimumContractMonths)
{
    public IReadOnlyList<FeeTier> Tiers { get; } = Bands.ValidateAndSort(Tiers, tier => tier.MaximumContractMonths, nameof(Tiers));
    public decimal MinimumFee { get; } = Guard.NonNegative(MinimumFee, nameof(MinimumFee));
    public decimal GreenFeeDiscountPercentage { get; } = Guard.InRange(GreenFeeDiscountPercentage, 0m, 100m, nameof(GreenFeeDiscountPercentage));
    public decimal PlugInHybridRateDiscount { get; } = Guard.NonNegative(PlugInHybridRateDiscount, nameof(PlugInHybridRateDiscount));
    // Must stay after Tiers, whose guard refuses an empty list or a null tier first.
    public int MinimumContractMonths { get; } = ValidateMinimumContractMonths(MinimumContractMonths, Tiers, nameof(MinimumContractMonths));

    /// <summary>
    /// Catches a fee schedule that starts after its own first tier has ended, a mistake that would leave
    /// that tier unused.
    /// </summary>
    private static int ValidateMinimumContractMonths(int minimumContractMonths, IReadOnlyList<FeeTier> tiers, string parameterName)
    {
        Guard.Positive(minimumContractMonths, parameterName);

        int shortestTierMonths = tiers.Min(tier => tier.MaximumContractMonths);

        return minimumContractMonths <= shortestTierMonths
            ? minimumContractMonths
            : throw new ArgumentOutOfRangeException(parameterName, minimumContractMonths, "Value must fall inside the shortest fee tier.");
    }
}
