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
    public int MinimumContractMonths { get; } = ValidateMinimumContractMonths(MinimumContractMonths, Tiers, nameof(MinimumContractMonths));

    // Runs after Tiers has been validated, so the list is known to be non-empty with no nulls. The
    // minimum must fall inside the first band, or that band could never apply.
    private static int ValidateMinimumContractMonths(int minimumContractMonths, IReadOnlyList<FeeTier> tiers, string parameterName)
    {
        Guard.Positive(minimumContractMonths, parameterName);

        int shortestTierMonths = tiers.Min(tier => tier.MaximumContractMonths);

        return minimumContractMonths <= shortestTierMonths
            ? minimumContractMonths
            : throw new ArgumentOutOfRangeException(parameterName, minimumContractMonths, "Value must fall inside the shortest fee tier.");
    }
}
