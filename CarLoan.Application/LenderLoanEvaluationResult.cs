using CarLoan.Domain.Fees;
using CarLoan.Domain.Models;

namespace CarLoan.Application;

public sealed record LenderLoanEvaluationResult(
    string LenderName,
    IReadOnlyList<LoanRuleResult> ValidationResults,
    decimal? MonthlyPayment,
    decimal? InterestRate,
    OriginationFee? OriginationFee,
    decimal RegistrationFee,
    decimal PaymentFee,
    decimal? Principal,
    decimal? TotalInterest,
    IReadOnlyList<PricingGap> PricingGaps,
    int? MaximumLoanPeriodInMonths)
{
    public bool IsAccepted => ValidationResults.All(rule => rule.IsValid);
}
