using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;
using Params = System.Collections.Generic.Dictionary<CarLoan.Domain.Models.LoanRuleParameter, decimal>;

namespace CarLoan.Domain.Validators;

public sealed class MaximumLoanRatioValidator(decimal maximumLoanRatio) : ILoanRule
{
    private readonly decimal _maximumLoanRatio = Guard.Positive(maximumLoanRatio, nameof(maximumLoanRatio));

    /// <summary>
    /// Checks that the buyer pays enough of the price themselves for the lender to finance the rest, and
    /// names the highest share it will finance if not.
    /// </summary>
    public LoanRuleResult Evaluate(Loan loan)
    {
        ArgumentNullException.ThrowIfNull(loan);

        return LoanRuleResult.Create(
            LoanRuleCode.MaximumLoanRatio,
            loan.Terms.LoanRatio <= _maximumLoanRatio,
            new Params { [LoanRuleParameter.Maximum] = _maximumLoanRatio });
    }
}
