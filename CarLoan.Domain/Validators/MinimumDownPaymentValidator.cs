using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MinimumDownPaymentValidator(decimal minimumDownPayment) : ILoanRule, IBoundingRule
{
    private readonly decimal _minimumDownPayment = Guard.Positive(minimumDownPayment, nameof(minimumDownPayment));

    /// <summary>
    /// Checks that the buyer puts enough of their own money into the car for the lender to take on the
    /// loan.
    /// </summary>
    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return LoanRuleResult.Create(
            LoanRuleCode.MinimumDownPayment,
            loan.Terms.DownPayment >= _minimumDownPayment,
            new Params { [LoanRuleParameter.Minimum] = _minimumDownPayment });
    }

    /// <summary>
    /// Contributes the smallest down payment the lender accepts, where the down payment slider starts. It
    /// also counts towards the lowest price worth offering.
    /// </summary>
    public LenderBounds Narrow(LenderBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        return bounds with { MinimumDownPayment = Math.Max(bounds.MinimumDownPayment, _minimumDownPayment) };
    }
}
