using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MaximumLoanPeriodValidator(LoanPeriodLimits limits) : ILoanRule, ILoanPeriodCap, IBoundingRule
{
    private readonly LoanPeriodLimits _limits = Guard.NotNull(limits, nameof(limits));

    /// <summary>
    /// Gives the longest term open to this car and share of the price borrowed, for the limit marked on the
    /// term slider.
    /// </summary>
    public int? MaximumLoanPeriodInMonths(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return _limits.MaximumLoanPeriodFor(loan.Terms.LoanRatio, loan.Car.Condition);
    }

    /// <summary>
    /// Checks that the loan is not spread over more months than the lender accepts. A failure names the
    /// limit for this particular car and financing.
    /// </summary>
    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        int limit = _limits.MaximumLoanPeriodFor(loan.Terms.LoanRatio, loan.Car.Condition);
        var parameters = new Params { [LoanRuleParameter.MaximumLoanPeriodMonths] = limit };

        if (limit < _limits.MaximumLoanPeriodMonths)
            parameters[LoanRuleParameter.LoanRatioThreshold] = _limits.UsedCarLoanRatioThreshold;

        return LoanRuleResult.Create(LoanRuleCode.MaximumLoanPeriod, loan.Terms.LoanPeriodInMonths <= limit, parameters);
    }

    /// <summary>
    /// Contributes the longest term the lender offers on any car, where the term slider ends.
    /// </summary>
    public LenderBounds Narrow(LenderBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        return bounds with { MaximumLoanPeriodInMonths = Math.Min(bounds.MaximumLoanPeriodInMonths ?? int.MaxValue, _limits.MaximumLoanPeriodMonths) };
    }
}
