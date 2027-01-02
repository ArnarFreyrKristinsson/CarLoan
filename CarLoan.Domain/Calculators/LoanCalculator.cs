namespace CarLoan.Domain.Calculators;

public sealed class LoanCalculator : ILoanCalculator
{
    /// <summary>
    /// Works out the instalment that covers interest and principal together, before the lender's payment
    /// fee goes on top.
    /// </summary>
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

    /// <summary>
    /// Works out the interest the buyer pays over the whole term, kept apart from the payment fee, which is
    /// not interest.
    /// </summary>
    // Uses the rounded annuity, as charged, not the exact one.
    public decimal CalculateTotalInterest(AnnuityTerms terms) =>
        CalculateAnnuityPayment(terms) * terms.LoanPeriodInMonths - terms.Principal;

    /// <summary>
    /// Gives the growth of the debt over the term without losing the precision an instalment is quoted in.
    /// </summary>
    // Repeated multiplication stays in decimal; Math.Pow would go through double and lose the cents.
    private static decimal Compound(decimal baseValue, int exponent) =>
        Enumerable.Repeat(baseValue, exponent).Aggregate(1m, (acc, x) => acc * x);
}
