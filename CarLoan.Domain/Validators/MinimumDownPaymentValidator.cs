using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MinimumDownPaymentValidator(decimal minimumDownPayment) : ILoanRule, IBoundingRule
{
    private readonly decimal _minimumDownPayment = Guard.Positive(minimumDownPayment, nameof(minimumDownPayment));

    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return LoanRuleResult.Create(
            LoanRuleCode.MinimumDownPayment,
            loan.Terms.DownPayment >= _minimumDownPayment,
            new Params { [LoanRuleParameter.Minimum] = _minimumDownPayment });
    }

    public LenderBounds Narrow(LenderBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        return bounds with { MinimumDownPayment = Math.Max(bounds.MinimumDownPayment, _minimumDownPayment) };
    }
}
