using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Application.Tests;

internal static class Outcomes
{
    public static LoanEvaluationOutcome.Evaluated Evaluated(this LoanEvaluationOutcome outcome) =>
        outcome.Should().BeOfType<LoanEvaluationOutcome.Evaluated>().Subject;

    public static LenderLoanEvaluationResult Lender(this LoanEvaluationOutcome outcome, string lenderName) =>
        outcome.Evaluated().Lenders.Single(result => result.LenderName == lenderName);

    public static LenderLoanEvaluationResult Lykill(this LoanEvaluationOutcome outcome) => outcome.Lender("Lykill");

    public static IEnumerable<LoanRuleCode> FailedCodes(this LenderLoanEvaluationResult result) =>
        result.ValidationResults.Where(rule => !rule.IsValid).Select(rule => rule.Code);
}
