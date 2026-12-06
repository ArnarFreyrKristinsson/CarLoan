using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MaximumLoanPeriodValidator(LoanPeriodLimits limits) : ILoanRule, ILoanPeriodCap, IBoundingRule
{
    private readonly LoanPeriodLimits _limits = Guard.NotNull(limits, nameof(limits));

    public int? MaximumLoanPeriodInMonths(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return _limits.MaximumLoanPeriodFor(loan.Terms.LoanRatio, loan.Car.Condition);
    }

    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        int period = loan.Terms.LoanPeriodInMonths;

        if (period > _limits.MaximumLoanPeriodMonths)
            return LoanRuleResult.Create(LoanRuleCode.MaximumLoanPeriod, false,
                new Params { [LoanRuleParameter.MaximumLoanPeriodMonths] = _limits.MaximumLoanPeriodMonths });

        if (period > _limits.MaximumLoanPeriodFor(loan.Terms.LoanRatio, loan.Car.Condition))
            return LoanRuleResult.Create(LoanRuleCode.MaximumLoanPeriod, false,
                new Params
                {
                    [LoanRuleParameter.LoanRatioThreshold] = _limits.UsedCarLoanRatioThreshold,
                    [LoanRuleParameter.MaximumLoanPeriodMonths] = _limits.UsedCarMaximumLoanPeriodMonths
                });

        return LoanRuleResult.Create(LoanRuleCode.MaximumLoanPeriod, true);
    }

    public LenderBounds Narrow(LenderBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        return bounds with { MaximumLoanPeriodInMonths = Math.Min(bounds.MaximumLoanPeriodInMonths ?? int.MaxValue, _limits.MaximumLoanPeriodMonths) };
    }
}
