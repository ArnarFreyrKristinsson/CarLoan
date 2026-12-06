using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class CarAgeValidator(CarAgeLimits limits) : ILoanRule, ILoanPeriodCap
{
    private const int MonthsPerYear = 12;

    private readonly CarAgeLimits _limits = Guard.NotNull(limits, nameof(limits));

    public int? MaximumLoanPeriodInMonths(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return MaximumCombinedYears(loan) is int maximumCombinedYears
            ? Math.Max(0, maximumCombinedYears - loan.Car.AgeInYears) * MonthsPerYear
            : null;
    }

    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        if (MaximumCombinedYears(loan) is not int maximumCombinedYears)
            return LoanRuleResult.Create(LoanRuleCode.CarAge, true);

        decimal combinedYears = loan.Car.AgeInYears + (decimal)loan.Terms.LoanPeriodInMonths / MonthsPerYear;

        return LoanRuleResult.Create(
            LoanRuleCode.CarAge,
            combinedYears <= maximumCombinedYears,
            new Params
            {
                [LoanRuleParameter.MaximumCombinedYears] = maximumCombinedYears,
                [LoanRuleParameter.LoanRatioThreshold] = _limits.LoanRatioThreshold,
                [LoanRuleParameter.CombinedYears] = combinedYears
            });
    }

    // New cars are exempt from the car-age caps.
    private int? MaximumCombinedYears(Loan loan) =>
        loan.Car.Condition == CarCondition.New ? null : _limits.MaximumCombinedYearsFor(loan.Terms.LoanRatio);
}
