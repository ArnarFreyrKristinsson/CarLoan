namespace CarLoan.Domain.Validators;

public sealed record LenderBounds(
    decimal? MinimumLoanAmount,
    decimal MinimumDownPayment,
    int? MinimumLoanPeriodInMonths,
    int? MaximumLoanPeriodInMonths)
{
    public static LenderBounds None { get; } = new(null, 0m, null, null);
}
