using CarLoan.Application;
using CarLoan.Domain.Fees;
using static CarLoan.Presentation.IcelandicFormat;

namespace CarLoan.Presentation;

// Read off the engine's answer: no figure is worked out here.
public sealed class ResultView
{
    private const string NoValue = "—";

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

    public string TotalInterest { get; private init; } = NoValue;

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
        new(PaymentState.AwaitingInput, Rows(null, null, feeDiscountOffered)) { Prompt = Messages.ForMissing(missing) };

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
        var errors = invalid.Errors.Select(Messages.ForInputError).ToList();

        return new(
            PaymentState.CannotBeCalculated,
            Rows(null, null, feeDiscountOffered),
            reasons: [.. errors.Select(Messages.AsReason).Distinct()],
            inputErrors: [.. errors.Where(error => error.Kind != MessageKind.NoLoan)]);
    }

    private static ResultView Evaluated(LoanEvaluationOutcome.Evaluated evaluated, bool feeDiscountOffered)
    {
        // The calculator is for one lender, so the engine's answer has one lender result
        // (ConfiguredEngineTests). A second lender needs a story before this changes.
        var lender = evaluated.Lenders.Single();
        var figures = Rows(evaluated.Loan, lender, feeDiscountOffered);
        var failedRules = lender.ValidationResults.Where(rule => !rule.IsValid).ToList();
        var outlook = Messages.TermOutlookFor(failedRules, lender.MaximumLoanPeriodInMonths);
        List<ScreenMessage> ruleMessages =
        [
            .. failedRules
                .Select(rule => Messages.ForRule(rule, lender.MaximumLoanPeriodInMonths, outlook, lender.LenderName))
                // Codes the screen does not know read the same, and each message is shown once.
                .Distinct()
        ];

        if (lender.MonthlyPayment is not decimal payment || lender.TotalInterest is not decimal totalInterest)
        {
            return new(
                PaymentState.CannotBeCalculated,
                figures,
                reasons: [.. lender.PricingGaps.Select(gap => Messages.ForPricingGap(gap, lender.LenderName))],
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

    private static List<FigureRow> Rows(LoanFigures? loan, LenderLoanEvaluationResult? lender, bool feeDiscountOffered)
    {
        OriginationFee? fee = lender?.OriginationFee;

        List<FigureRow> rows =
        [
            new(FigureKind.LoanAmount, Labels.LoanAmount, Text(loan?.LoanAmount, Krona)),
            new(FigureKind.FinancingRatio, Labels.FinancingRatio, Text(loan is null ? null : ShownShare.FinancingRatio(loan), Ratio)),
            new(FigureKind.InterestRate, Labels.InterestRate, Text(lender?.InterestRate, Rate)),
            new(FigureKind.OriginationFeeRate, Labels.OriginationFeeRate, Text(fee?.EffectiveRate, Rate)),
            new(FigureKind.OriginationFee, Labels.OriginationFee, Text(fee?.Amount, Krona), fee?.MinimumFeeApplied == true ? Labels.MinimumFee : null)
        ];

        if (feeDiscountOffered)
            rows.Add(new(FigureKind.AmountSaved, Labels.AmountSaved, Text(fee?.AmountSaved, Krona)));

        rows.Add(new(FigureKind.RegistrationFee, Labels.RegistrationFee, Text(lender?.RegistrationFee, Krona)));
        rows.Add(new(FigureKind.Principal, Labels.Principal, Text(lender?.Principal, Krona)));

        return rows;
    }

    private static string Text(decimal? value, Func<decimal, string> format) =>
        value is decimal number ? format(number) : NoValue;
}
