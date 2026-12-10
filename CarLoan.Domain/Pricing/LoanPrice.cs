using CarLoan.Domain.Fees;
using CarLoan.Domain.Models;

namespace CarLoan.Domain.Pricing;

public sealed record LoanPrice(
    decimal? InterestRate,
    OriginationFee? OriginationFee,
    decimal RegistrationFee,
    decimal PaymentFee,
    decimal? Principal,
    decimal? MonthlyPayment,
    decimal? TotalInterest,
    IReadOnlyList<PricingGap> PricingGaps);
