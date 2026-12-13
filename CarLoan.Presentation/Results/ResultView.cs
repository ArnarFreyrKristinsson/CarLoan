using CarLoan.Application;
using CarLoan.Presentation.Input;
using CarLoan.Presentation.Messages;
using CarLoan.Presentation.Wording;
using static CarLoan.Presentation.Wording.IcelandicFormat;

namespace CarLoan.Presentation.Results;

// Read off the engine's answer: no figure is worked out here.
public sealed class ResultView
{
    private readonly IReadOnlyList<ScreenMessage> _inputErrors;

    private ResultView(
        PaymentState state,
        IReadOnlyList<FigureRow> figures,
        IReadOnlyList<ScreenMessage>? reasons = null,
        IReadOnlyList<ScreenMessage>? ruleMessages = null,
        IReadOnlyList<ScreenMessage>? inputErrors = null)
    {
        State = state;
        Figures = figures;
        Reasons = reasons ?? [];
        RuleMessages = ruleMessages ?? [];
        _inputErrors = inputErrors ?? [];
    }

    public PaymentState State { get; }

    public string? MonthlyPayment { get; private init; }

    public string TotalInterest { get; private init; } = NoFigure;

    public string? PaymentFee { get; private init; }

    public string? PaymentFeeNote { get; private init; }

    public PaymentStatus? Status { get; private init; }

    public ScreenMessage? Prompt { get; private init; }

    public IReadOnlyList<ScreenMessage> Reasons { get; }

    public IReadOnlyList<ScreenMessage> RuleMessages { get; }

    public IReadOnlyList<FigureRow> Figures { get; }

    internal int? LongestTerm { get; private init; }

    public IReadOnlyList<ScreenMessage> MessagesFor(InputField field) =>
        [.. RuleMessages.Concat(Reasons).Where(message => message.Field == field)];

    public ScreenMessage? InputErrorFor(InputField field) =>
        _inputErrors.FirstOrDefault(error => error.Field == field);

    public static ResultView AwaitingInput(InputField missing, bool feeDiscountOffered) =>
        new(PaymentState.AwaitingInput, FigureRows.For(null, null, feeDiscountOffered)) { Prompt = MissingInputMessages.For(missing) };

    public static ResultView For(LoanEvaluationOutcome outcome, bool feeDiscountOffered)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        return outcome switch
        {
            LoanEvaluationOutcome.Evaluated evaluated => Evaluated(evaluated, feeDiscountOffered),
            LoanEvaluationOutcome.InvalidRequest invalid => Invalid(invalid, feeDiscountOffered),
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null)
        };
    }

    private static ResultView Invalid(LoanEvaluationOutcome.InvalidRequest invalid, bool feeDiscountOffered)
    {
        var errors = invalid.Errors.Select(InputErrorMessages.For).ToList();

        return new(
            PaymentState.CannotBeCalculated,
            FigureRows.For(null, null, feeDiscountOffered),
            reasons: [.. errors.Select(InputErrorMessages.AsReason).Distinct()],
            inputErrors: [.. errors.Where(error => error.Kind != MessageKind.NoLoan)]);
    }

    private static ResultView Evaluated(LoanEvaluationOutcome.Evaluated evaluated, bool feeDiscountOffered)
    {
        // The calculator is for one lender, so the engine's answer has one lender result
        // (ConfiguredEngineTests). A second lender needs a story before this changes.
        // Stryker disable once Linq: equivalent, because the UI's engine from LoanEngine.Create() always answers with exactly one lender, so Single and SingleOrDefault return the same result; they differ only on an empty list, which is outside the contract, and both versions throw there anyway.
        var lender = evaluated.Lenders.Single();
        var figures = FigureRows.For(evaluated.Loan, lender, feeDiscountOffered);
        var ruleMessages = RuleResultMessages.For(lender);

        if (lender.MonthlyPayment is not decimal payment || lender.TotalInterest is not decimal totalInterest)
        {
            return new(
                PaymentState.CannotBeCalculated,
                figures,
                reasons: [.. lender.PricingGaps.Select(gap => PricingGapMessages.For(gap, lender.LenderName))],
                ruleMessages: ruleMessages)
            {
                LongestTerm = lender.MaximumLoanPeriodInMonths
            };
        }

        string paymentFee = Krona(lender.PaymentFee);

        return new(lender.IsAccepted ? PaymentState.Available : PaymentState.NotOnTheseTerms, figures, ruleMessages: ruleMessages)
        {
            MonthlyPayment = Krona(payment),
            TotalInterest = Krona(totalInterest),
            PaymentFee = paymentFee,
            PaymentFeeNote = LoanText.PaymentFeeNote(paymentFee),
            Status = lender.IsAccepted
                ? new(StatusKind.MeetsLenderRules, LoanText.MeetsLenderRules)
                : new(StatusKind.NotOnTheseTerms, Labels.NotOnTheseTerms),
            LongestTerm = lender.MaximumLoanPeriodInMonths
        };
    }
}
