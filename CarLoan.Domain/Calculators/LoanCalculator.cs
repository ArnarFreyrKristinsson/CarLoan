namespace CarLoan.Domain.Calculators;

public sealed class LoanCalculator : ILoanCalculator
{
    public decimal CalculateAnnuityPayment(AnnuityTerms terms)
    {
        ArgumentNullException.ThrowIfNull(terms);

        if (terms.LoanPeriodInMonths <= 0)
            throw new ArgumentOutOfRangeException(nameof(terms), "Loan period must be greater than zero.");

        if (terms.InterestRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(terms), "Interest rate must be greater than zero.");

        decimal monthlyRate = terms.InterestRate / 100m / 12m;
        decimal compoundFactor = Compound(1 + monthlyRate, terms.LoanPeriodInMonths);

        return Math.Round(terms.Principal * monthlyRate * compoundFactor / (compoundFactor - 1), 2);
    }

    // P5 counts the payments as charged, so it uses the rounded annuity, not the exact one.
    public decimal CalculateTotalInterest(AnnuityTerms terms) =>
        CalculateAnnuityPayment(terms) * terms.LoanPeriodInMonths - terms.Principal;

    // Repeated multiplication stays in decimal; Math.Pow would go through double and lose the cents.
    private static decimal Compound(decimal baseValue, int exponent) =>
        Enumerable.Repeat(baseValue, exponent).Aggregate(1m, (acc, x) => acc * x);
}
