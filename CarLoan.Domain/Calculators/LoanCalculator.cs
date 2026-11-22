using CarLoan.Domain.Models;

namespace CarLoan.Domain.Calculators;

public class LoanCalculator() : ILoanCalculator
{
    public decimal CalculateAnnuityPayment(LoanTerms loanTerms)
    {
        ArgumentNullException.ThrowIfNull(loanTerms);

        if (loanTerms.LoanPeriodInMonths <= 0)
            throw new ArgumentOutOfRangeException(nameof(loanTerms), "Loan period must be greater than zero.");

        if (loanTerms.InterestRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(loanTerms), "Interest rate must be greater than zero.");

        decimal monthlyRate = loanTerms.InterestRate / 100m / 12m;
        decimal compoundFactor = DecimalPow(1 + monthlyRate, loanTerms.LoanPeriodInMonths);

        return Math.Round(loanTerms.Principal * monthlyRate * compoundFactor / (compoundFactor - 1), 2);
    }

    /// <summary>
    /// Every annuity payment, rounded as charged, less the principal they repay (P5).
    /// </summary>
    public decimal CalculateTotalInterest(LoanTerms loanTerms) =>
        CalculateAnnuityPayment(loanTerms) * loanTerms.LoanPeriodInMonths - loanTerms.Principal;

    internal static decimal DecimalPow(decimal baseValue, int exponent) =>
        Enumerable.Repeat(baseValue, exponent).Aggregate(1m, (acc, x) => acc * x);
}
