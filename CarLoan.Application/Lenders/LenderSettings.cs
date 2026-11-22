using CarLoan.Domain.Fees;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;

namespace CarLoan.Application.Lenders;

/// <summary>One lender's settings, as its JSON file in this folder states them.</summary>
internal sealed record LenderSettings(
    string Name,
    decimal MinAmount,
    decimal MaxAmount,
    int MinPeriod,
    decimal MinDownPayment,
    decimal MaxLoanRatio,
    LoanPeriodLimits PeriodLimits,
    CarAgeLimits CarAgeLimits,
    IReadOnlyList<RateTier> GeneralRateTiers,
    IReadOnlyList<RateTier> GreenRateTiers,
    OriginationFeeSettings FeeSettings,
    decimal RegistrationFee,
    decimal PaymentFee);
