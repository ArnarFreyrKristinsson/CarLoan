using CarLoan.Application;

namespace CarLoan.Presentation.Results;

// The ratio rounds up and the share down, to one decimal, so the ratio never shows on the wrong side
// of a limit and the two still add up to 100 (docs/api-contract.md, LoanFigures).
public static class ShownShare
{
    private const decimal TenthsPerPercent = 10m;

    public static decimal FinancingRatio(LoanFigures loan)
    {
        ArgumentNullException.ThrowIfNull(loan);
        return Math.Ceiling(loan.FinancingRatio * TenthsPerPercent) / TenthsPerPercent;
    }

    public static decimal DownPaymentShare(LoanFigures loan)
    {
        ArgumentNullException.ThrowIfNull(loan);
        return Math.Floor(loan.DownPaymentShare * TenthsPerPercent) / TenthsPerPercent;
    }
}
