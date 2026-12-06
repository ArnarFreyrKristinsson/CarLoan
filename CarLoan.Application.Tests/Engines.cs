using CarLoan.Domain.Calculators;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Pricing;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;

namespace CarLoan.Application.Tests;

internal static class Engines
{
    public static readonly LoanPricer Pricer = new(new LoanCalculator());

    public static MultiLenderLoanApplicationService Lykill() => With(LenderProfiles.Build());

    public static MultiLenderLoanApplicationService With(params LenderProfile[] lenders) =>
        With(lenders.ToDictionary(lender => lender.Name));

    public static MultiLenderLoanApplicationService With(IReadOnlyDictionary<string, LenderProfile> lenders) =>
        new(Pricer, lenders);

    // A made-up lender with one rate band and one fee band up to 90% and 84 months; its green rate
    // is 0.70 points below its general rate, as at Lykill.
    public static LenderProfile Lender(
        string name,
        IReadOnlyList<ILoanRule>? rules = null,
        decimal generalRate = 10.00m,
        decimal feeRate = 3.20m,
        decimal registrationFee = 0m,
        decimal paymentFee = 0m,
        decimal greenFeeDiscountPercentage = 50m,
        decimal plugInHybridRateDiscount = 1.00m) =>
        new(name,
            rules ?? [],
            new LoanInterestRateProvider(new RateTable([new RateTier(90m, generalRate)]), new RateTable([new RateTier(90m, generalRate - 0.70m)])),
            new OriginationFeeCalculator(new OriginationFeeSettings([new FeeTier(84, feeRate)], 18_000m, greenFeeDiscountPercentage, plugInHybridRateDiscount, 6)),
            registrationFee,
            paymentFee);
}
