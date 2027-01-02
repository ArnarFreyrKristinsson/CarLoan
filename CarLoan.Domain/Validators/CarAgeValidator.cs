using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class CarAgeValidator(CarAgeLimits limits, LoanPeriodLimits periodLimits) : ILoanRule, ILoanPeriodCap
{
    private const int MonthsPerYear = 12;

    private readonly CarAgeLimits _limits = Guard.NotNull(limits, nameof(limits));
    private readonly LoanPeriodLimits _periodLimits = Guard.NotNull(periodLimits, nameof(periodLimits));

    /// <summary>
    /// Finds the longest term a used car's age leaves room for, so the buyer sees the limit before choosing
    /// a term that breaks it. New cars have no such limit.
    /// </summary>
    public int? MaximumLoanPeriodInMonths(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return MaximumCombinedYears(loan) is int maximumCombinedYears
            ? MonthsLeftUnder(maximumCombinedYears, loan.Car.AgeInYears)
            : null;
    }

    /// <summary>
    /// Checks that a used car will not be too old by the time the loan is paid off. When borrowing a
    /// smaller share would change the limit, a failure says what it would allow.
    /// </summary>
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

        if (loan.Terms.LoanRatio > _limits.LoanRatioThreshold)
        {
            parameters[LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold] = LongestTermWithinThreshold(loan.Car.AgeInYears);
            parameters[LoanRuleParameter.MaximumCombinedYearsWithinThreshold] = _limits.MaximumCombinedYearsWithinThreshold;
        }

        return LoanRuleResult.Create(LoanRuleCode.CarAge, combinedYears <= maximumCombinedYears, parameters);
    }

    /// <summary>
    /// Settles which age limit applies to the car, and exempts new cars, for both the check and the longest
    /// term shown.
    /// </summary>
    private int? MaximumCombinedYears(Loan loan) =>
        loan.Car.Condition == CarCondition.New ? null : _limits.MaximumCombinedYearsFor(loan.Terms.LoanRatio);

    /// <summary>
    /// Finds the term the buyer could have by borrowing a smaller share of the price, so a declined loan
    /// comes with a way forward.
    /// </summary>
    private int LongestTermWithinThreshold(int carAgeInYears) =>
        Math.Min(
            _periodLimits.MaximumLoanPeriodFor(_limits.LoanRatioThreshold, CarCondition.Used),
            MonthsLeftUnder(_limits.MaximumCombinedYearsFor(_limits.LoanRatioThreshold), carAgeInYears));

    /// <summary>
    /// Turns a car-age limit into the loan length still open to the buyer, in the months that terms are
    /// chosen in.
    /// </summary>
    private static int MonthsLeftUnder(int maximumCombinedYears, int carAgeInYears) =>
        Math.Max(0, maximumCombinedYears - carAgeInYears) * MonthsPerYear;
}
