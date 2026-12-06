using CarLoan.Application;

namespace CarLoan.Web.Presentation;

// The down payment slider's ends (US-6 AC6): from the lowest down payment any lender accepts to 97%
// of the price, rounded down to a whole step. The 97% and the step are the screen's own limits, an
// owner decision (2026-11-26); the bottom end is the lenders' (docs/api-contract.md, GetLenderLimits).
public sealed record DownPaymentSliderEnds(decimal Minimum, decimal? Maximum)
{
    public const long Step = 10_000;

    private const decimal ShareOfPrice = 0.97m;

    public static DownPaymentSliderEnds From(IMultiLenderLoanApplicationService engine, decimal? purchasePrice)
    {
        decimal minimum = engine.GetLenderLimits().MinimumDownPayment;

        decimal? maximum = purchasePrice is decimal price && engine.IsValidPurchasePrice(price)
            ? Math.Floor(price * ShareOfPrice / Step) * Step
            : null;

        return new(minimum, maximum > minimum ? maximum : null);
    }
}
