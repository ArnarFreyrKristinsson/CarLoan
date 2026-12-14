using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class CarAgeValidator(CarAgeLimits limits, LoanPeriodLimits periodLimits) : ILoanRule, ILoanPeriodCap
{
    private const int MonthsPerYear = 12;

    private readonly CarAgeLimits _limits = Guard.NotNull(limits, nameof(limits));
    private readonly LoanPeriodLimits _periodLimits = Guard.NotNull(periodLimits, nameof(periodLimits));

    public int? MaximumLoanPeriodInMonths(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return MaximumCombinedYears(loan) is int maximumCombinedYears
            ? MonthsLeftUnder(maximumCombinedYears, loan.Car.AgeInYears)
            : null;
    }

    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        if (MaximumCombinedYears(loan) is not int maximumCombinedYears)
            return LoanRuleResult.Create(LoanRuleCode.CarAge, true);

        decimal combinedYears = loan.Car.AgeInYears + (decimal)loan.Terms.LoanPeriodInMonths / MonthsPerYear;

        var parameters = new Params
        {
            [LoanRuleParameter.MaximumCombinedYears] = maximumCombinedYears,
            [LoanRuleParameter.LoanRatioThreshold] = _limits.LoanRatioThreshold,
            [LoanRuleParameter.CombinedYears] = combinedYears
        };

        // Tells the user what lowering the financing to the threshold would allow, and the limit there (api-contract.md, US-5 AC3).
        if (loan.Terms.LoanRatio > _limits.LoanRatioThreshold)
        {
            parameters[LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold] = LongestTermWithinThreshold(loan.Car.AgeInYears);
            parameters[LoanRuleParameter.MaximumCombinedYearsWithinThreshold] = _limits.MaximumCombinedYearsWithinThreshold;
        }

        return LoanRuleResult.Create(LoanRuleCode.CarAge, combinedYears <= maximumCombinedYears, parameters);
    }

    // New cars are exempt from the car-age caps.
    private int? MaximumCombinedYears(Loan loan) =>
        loan.Car.Condition == CarCondition.New ? null : _limits.MaximumCombinedYearsFor(loan.Terms.LoanRatio);

    private int LongestTermWithinThreshold(int carAgeInYears) =>
        Math.Min(
            _periodLimits.MaximumLoanPeriodFor(_limits.LoanRatioThreshold, CarCondition.Used),
            MonthsLeftUnder(_limits.MaximumCombinedYearsFor(_limits.LoanRatioThreshold), carAgeInYears));

    private static int MonthsLeftUnder(int maximumCombinedYears, int carAgeInYears) =>
        Math.Max(0, maximumCombinedYears - carAgeInYears) * MonthsPerYear;
}
