using CarLoan.Application;

namespace CarLoan.Presentation.Screen;

// The lenders' limits come from the engine; the price slider's top end, the down payment slider's
// 97% and every step are the screen's own (owner decisions).
public sealed class CalculatorSliders
{
    private const decimal PriceTop = 30_000_000m;
    private const decimal PriceStep = 50_000m;
    private const decimal DownPaymentStep = 10_000m;
    private const decimal DownPaymentShareOfPrice = 0.97m;
    private const decimal TermStep = 1m;

    private readonly IMultiLenderLoanApplicationService _engine;
    private readonly decimal _minimumDownPayment;

    public CalculatorSliders(IMultiLenderLoanApplicationService engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        _engine = engine;

        var limits = engine.GetLenderLimits();
        _minimumDownPayment = limits.MinimumDownPayment;
        Price = new(limits.LowestPurchasePrice, PriceTop, PriceStep, IsDisabled: false);
        Term = new(limits.MinimumLoanPeriodInMonths, limits.MaximumLoanPeriodInMonths, TermStep, IsDisabled: false);
    }

    public SliderRange Price { get; }

    public SliderRange Term { get; }

    // With no top end above the bottom one there is nothing to slide over, so the slider is
    // disabled at its bottom end.
    public SliderRange DownPaymentFor(decimal? purchasePrice)
    {
        decimal? top = purchasePrice is decimal price && _engine.IsValidPurchasePrice(price)
            ? Math.Floor(price * DownPaymentShareOfPrice / DownPaymentStep) * DownPaymentStep
            : null;

        return top is decimal maximum && maximum > _minimumDownPayment
            ? new(_minimumDownPayment, maximum, DownPaymentStep, IsDisabled: false)
            : new(_minimumDownPayment, _minimumDownPayment, DownPaymentStep, IsDisabled: true);
    }
}
