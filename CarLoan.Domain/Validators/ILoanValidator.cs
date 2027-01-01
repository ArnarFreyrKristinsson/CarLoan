using CarLoan.Domain.Models;

namespace CarLoan.Domain.Validators;

public interface ILoanValidator
{
    /// <summary>
    /// Checks a loan against everything a lender demands, so the buyer learns all the reasons for a refusal
    /// at once.
    /// </summary>
    IReadOnlyList<LoanRuleResult> Validate(Loan loan);
}
