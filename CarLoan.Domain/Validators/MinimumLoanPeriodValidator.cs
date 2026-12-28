using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MinimumLoanPeriodValidator(int minimumLoanPeriodMonths) : ILoanRule, IBoundingRule
{
    private readonly int _minimumLoanPeriodMonths = Guard.Positive(minimumLoanPeriodMonths, nameof(minimumLoanPeriodMonths));

    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return LoanRuleResult.Create(
            LoanRuleCode.MinimumLoanPeriod,
            loan.Terms.LoanPeriodInMonths >= _minimumLoanPeriodMonths,
            new Params { [LoanRuleParameter.Minimum] = _minimumLoanPeriodMonths });
    }

    public LenderBounds Narrow(LenderBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        return bounds with { MinimumLoanPeriodInMonths = Math.Max(bounds.MinimumLoanPeriodInMonths ?? 0, _minimumLoanPeriodMonths) };
    }
}
