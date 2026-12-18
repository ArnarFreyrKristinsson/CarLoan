using CarLoan.Application;

namespace CarLoan.Presentation.Results;

// The ratio rounds up so it never shows on the wrong side of a limit; the share rounds down so the two add to 100.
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
