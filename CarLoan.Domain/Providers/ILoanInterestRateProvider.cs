using CarLoan.Domain.Models;

namespace CarLoan.Domain.Providers;

public interface ILoanInterestRateProvider
{
    /// <summary>
    /// Finds the yearly interest rate a lender charges for a loan, which drives both the monthly payment
    /// and the total interest.
    /// </summary>
    decimal? GetInterestRate(Loan loan);

    /// <summary>
    /// Reports the financing ratios a lender has rates for when the loan falls outside them, so the buyer
    /// can be told why there is no payment to show.
    /// </summary>
    PricingGap? FindPricingGap(Loan loan);
}
