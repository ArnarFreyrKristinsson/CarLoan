using System.Diagnostics.CodeAnalysis;
using CarLoan.Application.Requests;

namespace CarLoan.Application;

public abstract record LoanEvaluationOutcome
{
    // The private constructor closes the hierarchy: only the nested outcomes can derive from it.
    private LoanEvaluationOutcome()
    {
    }

    [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "docs/api-contract.md names the outcome LoanEvaluationOutcome.InvalidRequest; nesting is what keeps the outcome closed.")]
    public sealed record InvalidRequest(IReadOnlyList<InputError> Errors) : LoanEvaluationOutcome;

    [SuppressMessage("Design", "CA1034:Nested types should not be visible", Justification = "docs/api-contract.md names the outcome LoanEvaluationOutcome.Evaluated; nesting is what keeps the outcome closed.")]
    public sealed record Evaluated(IReadOnlyList<LenderLoanEvaluationResult> Lenders, LoanFigures Loan) : LoanEvaluationOutcome;
}
