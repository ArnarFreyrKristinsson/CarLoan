using CarLoan.Domain.Models;

namespace CarLoan.Application;

public sealed record LoanFigures(decimal LoanAmount, decimal FinancingRatio, decimal DownPaymentShare)
{
    /// <summary>
    /// Gives the figures that are the same at every lender, so they match whether or not the buyer has
    /// filled in the whole form.
    /// </summary>
    internal static LoanFigures From(LoanTerms terms) =>
        new(terms.LoanAmount, terms.LoanRatio, 100m - terms.LoanRatio);
}
