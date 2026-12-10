using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MinimumLoanAmountValidator(decimal minimumLoanAmount) : ILoanRule, IBoundingRule
{
    private readonly decimal _minimumLoanAmount = Guard.Positive(minimumLoanAmount, nameof(minimumLoanAmount));

    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return LoanRuleResult.Create(
            LoanRuleCode.MinimumLoanAmount,
            loan.Terms.LoanAmount >= _minimumLoanAmount,
            new Params { [LoanRuleParameter.Minimum] = _minimumLoanAmount });
    }

    public LenderBounds Narrow(LenderBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        return bounds with { MinimumLoanAmount = Math.Max(bounds.MinimumLoanAmount ?? 0, _minimumLoanAmount) };
    }
}
