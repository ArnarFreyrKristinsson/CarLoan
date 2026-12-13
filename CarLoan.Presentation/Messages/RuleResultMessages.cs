using CarLoan.Application;
using CarLoan.Domain.Models;
using CarLoan.Presentation.Input;
using static CarLoan.Presentation.Wording.IcelandicFormat;

namespace CarLoan.Presentation.Messages;

// The lender's failed rules as messages, each shown beside the input whose change fixes it.
internal static class RuleResultMessages
{
    private static readonly Dictionary<LoanRuleParameter, decimal> _noParameters = [];

    public static IReadOnlyList<ScreenMessage> For(LenderLoanEvaluationResult lender)
    {
        var failedRules = lender.ValidationResults.Where(rule => !rule.IsValid).ToList();
        var outlook = TermOutlookFor(failedRules, lender.MaximumLoanPeriodInMonths);

        return
        [
            .. failedRules
                .Select(rule => ForRule(rule, lender.MaximumLoanPeriodInMonths, outlook, lender.LenderName))
                // Codes the screen does not know read the same, and each message is shown once.
                .Distinct()
        ];
    }

    // A longest term of 0 set by the car's age: lower financing opens a term when the engine reports
    // one within the threshold, and otherwise no ratio does. Any other answer leaves the term open.
    private static TermOutlook TermOutlookFor(IEnumerable<LoanRuleResult> failedRules, int? longestTerm)
    {
        var carAge = failedRules.FirstOrDefault(rule => rule.Code == LoanRuleCode.CarAge);

        if (longestTerm != 0 || carAge is null)
            return TermOutlook.Open;

        return (carAge.Parameters ?? _noParameters).GetValueOrDefault(LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold) > 0
            ? TermOutlook.OpenAtLowerFinancing
            : TermOutlook.ClosedForCar;
    }

    private static ScreenMessage ForRule(LoanRuleResult rule, int? longestTerm, TermOutlook outlook, string lenderName)
    {
        var parameters = rule.Parameters ?? _noParameters;
        decimal termWithinThreshold = parameters.GetValueOrDefault(LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold);
        // The engine sends the term within the threshold exactly when the financing ratio is above it.
        bool aboveThreshold = parameters.ContainsKey(LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold);

        var kind = rule.Code switch
        {
            LoanRuleCode.MinimumLoanAmount => MessageKind.LoanAmountBelowMinimum,
            LoanRuleCode.MaximumLoanAmount => MessageKind.LoanAmountAboveMaximum,
            LoanRuleCode.MinimumDownPayment => MessageKind.DownPaymentBelowMinimum,
            // Lengthening is still a step on the way when lower financing opens a term, so only a car
            // too old at any ratio changes the minimum-term message.
            LoanRuleCode.MinimumLoanPeriod when outlook == TermOutlook.ClosedForCar => MessageKind.TermBelowMinimumWithNoTermForCar,
            LoanRuleCode.MinimumLoanPeriod => MessageKind.TermBelowMinimum,
            LoanRuleCode.MaximumLoanRatio => MessageKind.FinancingRatioAboveMaximum,
            // Shortening cannot make a loan when the car's age leaves no term at this ratio.
            LoanRuleCode.MaximumLoanPeriod when parameters.ContainsKey(LoanRuleParameter.LoanRatioThreshold) => outlook switch
            {
                TermOutlook.OpenAtLowerFinancing => MessageKind.TermAboveUsedCarMaximumWithNoTermLeft,
                TermOutlook.ClosedForCar => MessageKind.TermAboveUsedCarMaximumWithNoTermForCar,
                _ => MessageKind.TermAboveUsedCarMaximum
            },
            // The general limit applies at every ratio, so lower financing cannot fix it, and
            // shortening stays a step on the way unless no ratio opens a term.
            LoanRuleCode.MaximumLoanPeriod when outlook == TermOutlook.ClosedForCar => MessageKind.TermAboveMaximumWithNoTermForCar,
            LoanRuleCode.MaximumLoanPeriod => MessageKind.TermAboveMaximum,
            // The message follows the longest term the current inputs allow and, when none is left,
            // the same outlook as the term messages, so it sends nobody to a change that cannot help.
            LoanRuleCode.CarAge => longestTerm switch
            {
                null => MessageKind.CarAgeAboveMaximum,
                0 when outlook == TermOutlook.OpenAtLowerFinancing => MessageKind.CarAgeAllowsTermAtLowerFinancing,
                0 when aboveThreshold => MessageKind.CarAgeAllowsNoTermAtAnyFinancing,
                0 => MessageKind.CarAgeAllowsNoTerm,
                _ => MessageKind.CarAgeAllowsShorterTerm
            },
            _ => MessageKind.RuleNotMet
        };

        // A code the screen does not know has no input known to fix it, so it shows in the results only.
        // When no term is open above the threshold, only the down payment can bring one back; when
        // none is open at any ratio, only the car's age.
        var field = kind switch
        {
            MessageKind.CarAgeAllowsTermAtLowerFinancing or MessageKind.TermAboveUsedCarMaximumWithNoTermLeft => InputField.DownPayment,
            MessageKind.CarAgeAllowsNoTerm or MessageKind.CarAgeAllowsNoTermAtAnyFinancing or MessageKind.TermBelowMinimumWithNoTermForCar
                or MessageKind.TermAboveMaximumWithNoTermForCar or MessageKind.TermAboveUsedCarMaximumWithNoTermForCar => InputField.CarAge,
            _ => rule.Code switch
            {
                LoanRuleCode.MinimumLoanPeriod or LoanRuleCode.MaximumLoanPeriod or LoanRuleCode.CarAge => InputField.Term,
                LoanRuleCode.MinimumLoanAmount or LoanRuleCode.MaximumLoanAmount or LoanRuleCode.MinimumDownPayment
                    or LoanRuleCode.MaximumLoanRatio => InputField.DownPayment,
                _ => InputField.None
            }
        };

        string? limit = LimitFor(kind, parameters, longestTerm);
        string? basis = BasisFor(kind, parameters);

        // Offered only when the engine reports a term at the threshold or below, so a car too old
        // even there is not sent to the down payment.
        bool lowerFinancingOpensTerm = termWithinThreshold > 0
            && kind is MessageKind.CarAgeAllowsShorterTerm or MessageKind.CarAgeAllowsTermAtLowerFinancing;
        // A car too old at any ratio is told the band its limit belongs to as well.
        string? threshold = lowerFinancingOpensTerm || kind == MessageKind.CarAgeAllowsNoTermAtAnyFinancing
            ? Limit(parameters.GetValueOrDefault(LoanRuleParameter.LoanRatioThreshold))
            : null;
        string? termAtThreshold = lowerFinancingOpensTerm ? MonthsAfterPreposition(termWithinThreshold) : null;
        // A car too old at any ratio is told the limit at the threshold or below too, so it sees why
        // lower financing does not help either (owner decision 2026-12-10).
        string? limitWithinThreshold = kind == MessageKind.CarAgeAllowsNoTermAtAnyFinancing
            ? Years(parameters.GetValueOrDefault(LoanRuleParameter.MaximumCombinedYearsWithinThreshold))
            : null;

        // The figures are named on the message first and the text reads them by name, so a figure
        // cannot land in another's place in the wording.
        var figures = new ScreenMessage(
            kind,
            field,
            // Stryker disable once String: equivalent, because the placeholder Text is never read: LoanText.Rule uses only Kind, Limit, Basis, Threshold, TermWithinThreshold and LimitWithinThreshold, and `with { Text = ... }` replaces it before the message is returned.
            Text: string.Empty,
            Limit: limit,
            Basis: basis,
            Threshold: threshold,
            TermWithinThreshold: termAtThreshold,
            LimitWithinThreshold: limitWithinThreshold);

        return figures with { Text = LoanText.Rule(figures, lenderName) };
    }

    // The limit that applies (US-5 AC3), written in the form its message uses.
    private static string? LimitFor(MessageKind kind, IReadOnlyDictionary<LoanRuleParameter, decimal> parameters, int? longestTerm)
    {
        decimal Parameter(LoanRuleParameter key) => parameters.GetValueOrDefault(key);

        return kind switch
        {
            MessageKind.LoanAmountBelowMinimum or MessageKind.DownPaymentBelowMinimum => Krona(Parameter(LoanRuleParameter.Minimum)),
            MessageKind.LoanAmountAboveMaximum => Krona(Parameter(LoanRuleParameter.Maximum)),
            MessageKind.TermBelowMinimum or MessageKind.TermBelowMinimumWithNoTermForCar => Months(Parameter(LoanRuleParameter.Minimum)),
            MessageKind.FinancingRatioAboveMaximum => Limit(Parameter(LoanRuleParameter.Maximum)),
            MessageKind.TermAboveUsedCarMaximum or MessageKind.TermAboveUsedCarMaximumWithNoTermLeft
                or MessageKind.TermAboveUsedCarMaximumWithNoTermForCar or MessageKind.TermAboveMaximum
                or MessageKind.TermAboveMaximumWithNoTermForCar => Months(Parameter(LoanRuleParameter.MaximumLoanPeriodMonths)),
            MessageKind.CarAgeAllowsShorterTerm => MonthsAfterPreposition(longestTerm ?? 0),
            MessageKind.CarAgeAllowsNoTerm or MessageKind.CarAgeAllowsNoTermAtAnyFinancing or MessageKind.CarAgeAllowsTermAtLowerFinancing
                or MessageKind.CarAgeAboveMaximum => Years(Parameter(LoanRuleParameter.MaximumCombinedYears)),
            _ => null
        };
    }

    private static string? BasisFor(MessageKind kind, IReadOnlyDictionary<LoanRuleParameter, decimal> parameters) => kind switch
    {
        MessageKind.TermAboveUsedCarMaximum or MessageKind.TermAboveUsedCarMaximumWithNoTermLeft
            or MessageKind.TermAboveUsedCarMaximumWithNoTermForCar => Limit(parameters.GetValueOrDefault(LoanRuleParameter.LoanRatioThreshold)),
        MessageKind.CarAgeAllowsShorterTerm => Years(parameters.GetValueOrDefault(LoanRuleParameter.MaximumCombinedYears)),
        _ => null
    };
}
