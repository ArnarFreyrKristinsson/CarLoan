using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MinimumLoanAmountValidator(decimal minimumLoanAmount) : ILoanRule, IBoundingRule
{
    private readonly decimal _minimumLoanAmount = Guard.Positive(minimumLoanAmount, nameof(minimumLoanAmount));

    /// <summary>
    /// Checks the loan against the smallest one the lender grants, so a buyer who borrows too little is
    /// told the amount to reach.
    /// </summary>
    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return LoanRuleResult.Create(
            LoanRuleCode.MinimumLoanAmount,
            loan.Terms.LoanAmount >= _minimumLoanAmount,
            new Params { [LoanRuleParameter.Minimum] = _minimumLoanAmount });
    }

    /// <summary>
    /// Contributes the smallest loan the lender grants, which together with the smallest down payment sets
    /// the lowest price on the calculator's slider.
    /// </summary>
    public LenderBounds Narrow(LenderBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);

        return bounds with { MinimumLoanAmount = Math.Max(bounds.MinimumLoanAmount ?? 0, _minimumLoanAmount) };
    }
}
