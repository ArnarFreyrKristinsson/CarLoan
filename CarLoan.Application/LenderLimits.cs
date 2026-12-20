namespace CarLoan.Application;

public sealed record LenderLimits(
    decimal LowestPurchasePrice,
    decimal MinimumDownPayment,
    int MinimumLoanPeriodInMonths,
    int MaximumLoanPeriodInMonths);
