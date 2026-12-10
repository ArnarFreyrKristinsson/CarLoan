using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using CarLoan.Domain.Schedules;

namespace CarLoan.Domain.Fees;

public sealed class OriginationFeeCalculator(OriginationFeeSettings settings) : IOriginationFeeCalculator
{
    private const int MoneyDecimals = 2;

    private readonly OriginationFeeSettings _settings = Guard.NotNull(settings, nameof(settings));

    public OriginationFee? Calculate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        if (FeeRateFor(loan.Terms.LoanPeriodInMonths) is not decimal feeRate)
            return null;

        decimal loanAmount = loan.Terms.LoanAmount;
        decimal effectiveRate = DiscountedRate(loan.Car.Category, feeRate);

        decimal discountedFee = Money(loanAmount * effectiveRate / 100m);
        decimal undiscountedFee = Money(loanAmount * feeRate / 100m);

        decimal amount = Math.Max(discountedFee, _settings.MinimumFee);

        return new OriginationFee(
            amount,
            Math.Max(0m, undiscountedFee - amount),
            effectiveRate,
            discountedFee < _settings.MinimumFee);
    }

    public PricingGap? FindPricingGap(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return FeeRateFor(loan.Terms.LoanPeriodInMonths) is null
            ? new PricingGap(PricingGapCode.OriginationFee, _settings.MinimumContractMonths, UpperBound(_settings.Tiers[^1]))
            : null;
    }

    public bool OffersDiscountFor(VehicleCategory category) =>
        _settings.Tiers.Any(tier => DiscountedRate(category, tier.FeeRate) < tier.FeeRate);

    private decimal? FeeRateFor(int contractMonths) =>
        contractMonths < _settings.MinimumContractMonths
            ? null
            : Bands.Covering(_settings.Tiers, UpperBound, contractMonths)?.FeeRate;

    // A plug-in hybrid has percentage points taken off the rate; a green vehicle has the fee amount
    // discounted, which is the same as scaling the rate by the same percentage. The two discounts are
    // never combined: a plug-in hybrid is not green.
    private decimal DiscountedRate(VehicleCategory category, decimal feeRate) =>
        category.IsGreen() ? feeRate * (100m - _settings.GreenFeeDiscountPercentage) / 100m
        : category == VehicleCategory.PlugInHybrid ? Math.Max(0m, feeRate - _settings.PlugInHybridRateDiscount)
        : feeRate;

    private static decimal UpperBound(FeeTier tier) => tier.MaximumContractMonths;

    private static decimal Money(decimal value) => Math.Round(value, MoneyDecimals);
}
