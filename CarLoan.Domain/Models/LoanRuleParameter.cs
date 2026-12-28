namespace CarLoan.Domain.Models;

public enum LoanRuleParameter
{
    Minimum,
    Maximum,
    MaximumLoanPeriodMonths,
    LoanRatioThreshold,
    MaximumCombinedYears,
    CombinedYears,
    MaximumLoanPeriodMonthsWithinThreshold,
    MaximumCombinedYearsWithinThreshold
}
