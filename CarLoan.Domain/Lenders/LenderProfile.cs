using CarLoan.Domain.Fees;
using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;

namespace CarLoan.Domain.Lenders;

public sealed record LenderProfile(
    string Name,
    IReadOnlyList<ILoanRule> Rules,
    ILoanInterestRateProvider RateProvider,
    IOriginationFeeCalculator FeeCalculator,
    decimal RegistrationFee,
    decimal PaymentFee)
{
    public string Name { get; } = Guard.NotNull(Name, nameof(Name));
    // A copy, so a caller changing its list later cannot make Bounds disagree with Validator.
    public IReadOnlyList<ILoanRule> Rules { get; } = [.. Guard.NoNullElements(Rules, nameof(Rules))];
    public ILoanInterestRateProvider RateProvider { get; } = Guard.NotNull(RateProvider, nameof(RateProvider));
    public IOriginationFeeCalculator FeeCalculator { get; } = Guard.NotNull(FeeCalculator, nameof(FeeCalculator));
    public decimal RegistrationFee { get; } = Guard.NonNegative(RegistrationFee, nameof(RegistrationFee));
    public decimal PaymentFee { get; } = Guard.NonNegative(PaymentFee, nameof(PaymentFee));

    // Must stay after Rules, whose guard refuses a null or a null entry first.
    public ILoanValidator Validator { get; } = new LoanValidator(Rules);

    public LenderBounds Bounds => Rules.OfType<IBoundingRule>().Aggregate(LenderBounds.None, (bounds, rule) => rule.Narrow(bounds));

    /// <summary>
    /// Finds the longest term this lender allows for a particular loan, which the buyer sees marked on the
    /// term slider.
    /// </summary>
    public int? MaximumLoanPeriodInMonths(Loan loan) =>
        Rules.OfType<ILoanPeriodCap>().Min(cap => cap.MaximumLoanPeriodInMonths(loan));
}
