using CarLoan.Application;
using CarLoan.Application.Requests;

namespace CarLoan.Presentation;

public sealed class CalculatorScreen
{
    private readonly IMultiLenderLoanApplicationService _engine;
    private readonly CalculatorSliders _sliders;

    // The down payment the user set. A lower price cuts the down payment to the price; this is what
    // comes back when the price rises again (human decision).
    private decimal? _chosenDownPayment;

    public CalculatorScreen(IMultiLenderLoanApplicationService engine)
    {
        // Stryker disable once Statement: equivalent, because with a null engine the very next statement, new CalculatorSliders(engine), throws the same ArgumentNullException with the same parameter name "engine" before any state is set, so a caller sees the same exception.
        ArgumentNullException.ThrowIfNull(engine);
        _engine = engine;
        _sliders = new CalculatorSliders(engine);
        _chosenDownPayment = DownPayment;
        Evaluate();
    }

    public RequestedVehicleCategory Category { get; private set; } = RequestedVehicleCategory.ElectricOrHydrogen;

    public RequestedCarCondition Condition { get; private set; } = RequestedCarCondition.New;

    // Kept while the car is new, so switching back to used restores it.
    public decimal? CarAge { get; private set; }

    public decimal? Price { get; private set; } = 5_000_000m;

    public decimal? DownPayment { get; private set; } = 1_000_000m;

    public decimal? Term { get; private set; } = 60m;

    public bool ShowsCarAge => Condition == RequestedCarCondition.Used;

    public ResultView Results { get; private set; } = default!;

    public SliderRange PriceSlider => _sliders.Price;

    public SliderRange TermSlider => _sliders.Term;

    public SliderRange DownPaymentSlider { get; private set; } = default!;

    public SliderMarker? TermMarker
    {
        get
        {
            if (Results.LongestTerm is not int months || months < TermSlider.Minimum || months >= TermSlider.Maximum)
                return null;

            string figure = IcelandicFormat.MonthsShort(months);
            return new(months, figure, LoanText.TermMarker(figure));
        }
    }

    public string? DownPaymentShare { get; private set; }

    public string? DownPaymentShareHint => DownPaymentShare is string share ? LoanText.DownPaymentShareHint(share) : null;

    public void ChooseCategory(RequestedVehicleCategory category)
    {
        Category = category;
        Evaluate();
    }

    public void ChooseCondition(RequestedCarCondition condition)
    {
        Condition = condition;
        Evaluate();
    }

    public void CommitCarAge(FieldCommit commit)
    {
        ArgumentNullException.ThrowIfNull(commit);
        CarAge = commit.Value;
        Evaluate();
    }

    public NoticeChange CommitPrice(FieldCommit commit)
    {
        ArgumentNullException.ThrowIfNull(commit);
        Price = commit.Value;

        // A typed price only cuts the down payment once the user leaves the field, so a half-typed
        // price never takes their down payment with it.
        var notice = commit.Source == CommitSource.TypingPause ? null : FitDownPaymentToPrice();

        Evaluate();
        return notice is null ? NoticeChange.Keep : NoticeChange.Show(notice);
    }

    // The user has set the down payment now, so a note about a change the screen made to it no
    // longer applies.
    public NoticeChange CommitDownPayment(FieldCommit commit)
    {
        ArgumentNullException.ThrowIfNull(commit);
        DownPayment = commit.Value;
        _chosenDownPayment = commit.Value;
        var change = NoticeChange.Clear;

        if (commit.Source == CommitSource.LeftField && Price is decimal price && commit.Value > price)
        {
            DownPayment = price;
            _chosenDownPayment = price;
            change = NoticeChange.Show(Notices.Of(NoticeKind.DownPaymentLoweredToPrice));
        }

        Evaluate();
        return change;
    }

    public void CommitTerm(FieldCommit commit)
    {
        ArgumentNullException.ThrowIfNull(commit);
        Term = commit.Value;
        Evaluate();
    }

    private Notice? FitDownPaymentToPrice()
    {
        if (Price is not decimal price || _chosenDownPayment is not decimal chosen)
            return null;

        decimal fitted = Math.Min(chosen, price);
        if (fitted == DownPayment)
            return null;

        bool lowered = DownPayment is decimal current && fitted < current;
        DownPayment = fitted;

        return Notices.Of(
            lowered ? NoticeKind.DownPaymentLoweredToPrice
            : fitted == chosen ? NoticeKind.DownPaymentBackToChosen
            : NoticeKind.DownPaymentRaisedWithPrice);
    }

    private void Evaluate()
    {
        Results = MissingInput() is InputField missing
            ? ResultView.AwaitingInput(missing, _engine.OffersFeeDiscount(Category))
            : ResultView.For(_engine.EvaluateLoanRequest(Request()), _engine.OffersFeeDiscount(Category));

        // Asked apart from the request, so the down payment's share stays while another field is
        // empty or has an error. An empty down payment shows the share of none, as a typed 0 does
        // (owner decision, 2026-11-15).
        var figures = Price is decimal price ? _engine.CalculateLoanFigures(price, DownPayment ?? 0m) : null;
        DownPaymentShare = figures is null ? null : IcelandicFormat.Ratio(ShownShare.DownPaymentShare(figures));

        DownPaymentSlider = _sliders.DownPaymentFor(Price);
    }

    // The screen's own check stops at "filled in"; ranges are the engine's.
    private InputField? MissingInput() =>
        ShowsCarAge && CarAge is null ? InputField.CarAge
        : Price is null ? InputField.PurchasePrice
        : DownPayment is null ? InputField.DownPayment
        : Term is null ? InputField.Term
        : null;

    private LoanRequest Request() => new(
        Price!.Value,
        DownPayment!.Value,
        (int)Term!.Value,
        Condition,
        Category,
        ShowsCarAge ? (int)CarAge!.Value : null);
}
