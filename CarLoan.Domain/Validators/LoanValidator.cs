using CarLoan.Domain.Guards;
using CarLoan.Domain.Models;

namespace CarLoan.Domain.Validators;

public sealed class LoanValidator(IEnumerable<ILoanRule> rules) : ILoanValidator
{
    private readonly IReadOnlyList<ILoanRule> _rules =
        Guard.NoNullElements([.. Guard.NotNull(rules, nameof(rules))], nameof(rules));

    /// <summary>
    /// Collects the outcome of every rule, passed or failed, so a buyer does not fix one problem only to be
    /// met by the next.
    /// </summary>
    public IReadOnlyList<LoanRuleResult> Validate(Loan loan) => [.. _rules.Select(rule => rule.Evaluate(loan))];
}
