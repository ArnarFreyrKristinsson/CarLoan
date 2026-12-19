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

        int limit = _limits.MaximumLoanPeriodFor(loan.Terms.LoanRatio, loan.Car.Condition);
        var parameters = new Params { [LoanRuleParameter.MaximumLoanPeriodMonths] = limit };

        if (limit < _limits.MaximumLoanPeriodMonths)
            parameters[LoanRuleParameter.LoanRatioThreshold] = _limits.UsedCarLoanRatioThreshold;

        return LoanRuleResult.Create(LoanRuleCode.MaximumLoanPeriod, loan.Terms.LoanPeriodInMonths <= limit, parameters);
    }

    public LenderBounds Narrow(LenderBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        return bounds with { MaximumLoanPeriodInMonths = Math.Min(bounds.MaximumLoanPeriodInMonths ?? int.MaxValue, _limits.MaximumLoanPeriodMonths) };
    }
}
