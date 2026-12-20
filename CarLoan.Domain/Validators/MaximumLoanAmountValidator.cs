using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MaximumLoanAmountValidator(decimal maximumLoanAmount) : ILoanRule
{
    private readonly decimal _maximumLoanAmount = Guard.Positive(maximumLoanAmount, nameof(maximumLoanAmount));

    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return LoanRuleResult.Create(
            LoanRuleCode.MaximumLoanAmount,
            loan.Terms.LoanAmount <= _maximumLoanAmount,
            new Params { [LoanRuleParameter.Maximum] = _maximumLoanAmount });
    }
}
