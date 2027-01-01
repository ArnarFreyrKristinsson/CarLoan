using CarLoan.Domain.Models;

namespace CarLoan.Domain.Validators;

public interface ILoanRule
{
    /// <summary>
    /// Checks a loan against one of the lender's conditions and reports it on its own, so the buyer gets a
    /// separate reason for each one that fails.
    /// </summary>
    LoanRuleResult Evaluate(Loan loan);
}
