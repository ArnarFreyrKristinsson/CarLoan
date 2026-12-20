using CarLoan.Domain.Models;

namespace CarLoan.Application;

public sealed record LoanFigures(decimal LoanAmount, decimal FinancingRatio, decimal DownPaymentShare)
{
    internal static LoanFigures From(LoanTerms terms) =>
        new(terms.LoanAmount, terms.LoanRatio, 100m - terms.LoanRatio);
}
