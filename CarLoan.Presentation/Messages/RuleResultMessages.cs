using CarLoan.Application;
using CarLoan.Domain.Models;
using CarLoan.Presentation.Input;
using static CarLoan.Presentation.Wording.IcelandicFormat;

namespace CarLoan.Presentation.Messages;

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
                .Distinct()
        ];
    }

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
        bool aboveThreshold = parameters.ContainsKey(LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold);

        var kind = rule.Code switch
        {
            LoanRuleCode.MinimumLoanAmount => MessageKind.LoanAmountBelowMinimum,
            LoanRuleCode.MaximumLoanAmount => MessageKind.LoanAmountAboveMaximum,
            LoanRuleCode.MinimumDownPayment => MessageKind.DownPaymentBelowMinimum,
            LoanRuleCode.MinimumLoanPeriod when outlook == TermOutlook.ClosedForCar => MessageKind.TermBelowMinimumWithNoTermForCar,
            LoanRuleCode.MinimumLoanPeriod => MessageKind.TermBelowMinimum,
            LoanRuleCode.MaximumLoanRatio => MessageKind.FinancingRatioAboveMaximum,
            LoanRuleCode.MaximumLoanPeriod when parameters.ContainsKey(LoanRuleParameter.LoanRatioThreshold) => outlook switch
            {
                TermOutlook.OpenAtLowerFinancing => MessageKind.TermAboveUsedCarMaximumWithNoTermLeft,
                TermOutlook.ClosedForCar => MessageKind.TermAboveUsedCarMaximumWithNoTermForCar,
                _ => MessageKind.TermAboveUsedCarMaximum
            },
            LoanRuleCode.MaximumLoanPeriod when outlook == TermOutlook.ClosedForCar => MessageKind.TermAboveMaximumWithNoTermForCar,
            LoanRuleCode.MaximumLoanPeriod => MessageKind.TermAboveMaximum,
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

        bool lowerFinancingOpensTerm = termWithinThreshold > 0
            && kind is MessageKind.CarAgeAllowsShorterTerm or MessageKind.CarAgeAllowsTermAtLowerFinancing;
        string? threshold = lowerFinancingOpensTerm || kind == MessageKind.CarAgeAllowsNoTermAtAnyFinancing
            ? Limit(parameters.GetValueOrDefault(LoanRuleParameter.LoanRatioThreshold))
            : null;
        string? termAtThreshold = lowerFinancingOpensTerm ? MonthsAfterPreposition(termWithinThreshold) : null;
        string? limitWithinThreshold = kind == MessageKind.CarAgeAllowsNoTermAtAnyFinancing
            ? Years(parameters.GetValueOrDefault(LoanRuleParameter.MaximumCombinedYearsWithinThreshold))
            : null;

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
