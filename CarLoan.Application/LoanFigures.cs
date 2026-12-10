using CarLoan.Domain.Models;

namespace CarLoan.Application;

public sealed record LoanFigures(decimal LoanAmount, decimal FinancingRatio, decimal DownPaymentShare)
{
    // From the Domain's terms, so the ratio reported is the one the rules evaluate.
    internal static LoanFigures From(LoanTerms terms) =>
        new(terms.LoanAmount, terms.LoanRatio, 100m - terms.LoanRatio);
}
