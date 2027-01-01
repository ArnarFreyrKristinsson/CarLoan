using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using CarLoan.Domain.Schedules;

namespace CarLoan.Domain.Fees;

public sealed class OriginationFeeCalculator(OriginationFeeSettings settings) : IOriginationFeeCalculator
{
    private const int MoneyDecimals = 2;

    private readonly OriginationFeeSettings _settings = Guard.NotNull(settings, nameof(settings));

    /// <summary>
    /// Works out the fee the buyer is charged for the loan, and how much the discount for their type of
    /// vehicle saves them.
    /// </summary>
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

    /// <summary>
    /// Explains a missing fee by naming the terms the fee schedule covers, since without a fee there is no
    /// payment to show.
    /// </summary>
    public PricingGap? FindPricingGap(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return FeeRateFor(loan.Terms.LoanPeriodInMonths) is null
            ? new PricingGap(PricingGapCode.OriginationFee, _settings.MinimumContractMonths, UpperBound(_settings.Tiers[^1]))
            : null;
    }

    /// <summary>
    /// Tells whether this lender's fee schedule favours a type of vehicle, whatever the loan looks like, so
    /// the screen knows to include the amount saved even before there is a figure for it.
    /// </summary>
    public bool OffersDiscountFor(VehicleCategory category) =>
        _settings.Tiers.Any(tier => DiscountedRate(category, tier.FeeRate) < tier.FeeRate);

    /// <summary>
    /// Finds the fee rate for a contract length. A term the schedule does not cover has no rate, and so no
    /// price.
    /// </summary>
    private decimal? FeeRateFor(int contractMonths) =>
        contractMonths < _settings.MinimumContractMonths
            ? null
            : Bands.Covering(_settings.Tiers, UpperBound, contractMonths)?.FeeRate;

    /// <summary>
    /// Gives green cars and plug-in hybrids their own, different discounts on the origination fee.
    /// </summary>
    private decimal DiscountedRate(VehicleCategory category, decimal feeRate) =>
        category.IsGreen() ? feeRate * (100m - _settings.GreenFeeDiscountPercentage) / 100m
        : category == VehicleCategory.PlugInHybrid ? Math.Max(0m, feeRate - _settings.PlugInHybridRateDiscount)
        : feeRate;

    /// <summary>
    /// Marks where a fee tier ends, which lets the fee schedule share its band lookup with the interest
    /// rates.
    /// </summary>
    private static decimal UpperBound(FeeTier tier) => tier.MaximumContractMonths;

    /// <summary>
    /// Keeps fees in the precision they are charged in, so the fee and the amount saved are real sums of
    /// money.
    /// </summary>
    private static decimal Money(decimal value) => Math.Round(value, MoneyDecimals);
}
