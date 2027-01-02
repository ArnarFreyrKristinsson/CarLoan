using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;

namespace CarLoan.Domain.Providers;

public sealed class LoanInterestRateProvider(RateTable general, RateTable green) : ILoanInterestRateProvider
{
    private readonly RateTable _general = Guard.NotNull(general, nameof(general));
    private readonly RateTable _green = Guard.NotNull(green, nameof(green));

    /// <summary>
    /// Finds the interest rate for this car and share of the price borrowed, giving green cars their lower
    /// rates.
    /// </summary>
    public decimal? GetInterestRate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return TableFor(loan).GetRate(loan.Terms.LoanRatio);
    }

    /// <summary>
    /// Explains a missing interest rate by naming the financing ratios the lender does have rates for.
    /// </summary>
    public PricingGap? FindPricingGap(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return TableFor(loan).FindGap(loan.Terms.LoanRatio);
    }

    /// <summary>
    /// Decides whether a car gets the green rates or the general ones, so the rate and the reason for a
    /// missing one come from the same table.
    /// </summary>
    private RateTable TableFor(Loan loan) => loan.Car.IsGreen ? _green : _general;
}
