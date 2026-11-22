using CarLoan.Application.Lenders;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;

namespace CarLoan.Application;

public static class LenderProfiles
{
    public static IReadOnlyDictionary<string, LenderProfile> Build()
    {
        var lykill = CreateStandardProfile(LoadSettings("Lenders.lykill.json"));

        return new Dictionary<string, LenderProfile>
        {
            [lykill.Name] = lykill
        };
    }

    private static LenderSettings LoadSettings(string resourceName)
    {
        using var stream = typeof(LenderProfiles).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Lender settings resource '{resourceName}' is missing.");

        return LenderSettingsReader.Read<LenderSettings>(stream, resourceName);
    }

    private static IEnumerable<ILoanRule> StandardRules(LenderSettings lenderSettings) =>
    [
        new MinimumLoanAmountValidator(lenderSettings.MinAmount),
        new MaximumLoanAmountValidator(lenderSettings.MaxAmount),
        new MinimumLoanPeriodValidator(lenderSettings.MinPeriod),
        new MinimumDownPaymentValidator(lenderSettings.MinDownPayment),
        new MaximumLoanRatioValidator(lenderSettings.MaxLoanRatio),
        new MaximumLoanPeriodValidator(lenderSettings.PeriodLimits),
        new CarAgeValidator(lenderSettings.CarAgeLimits)
    ];

    private static LoanInterestRateProvider BuildRateProvider(LenderSettings lenderSettings) =>
        new(new RateTable(lenderSettings.GeneralRateTiers),
            new RateTable(lenderSettings.GreenRateTiers));

    private static LenderProfile CreateStandardProfile(LenderSettings lenderSettings) =>
        new(lenderSettings.Name,
            [.. StandardRules(lenderSettings)],
            BuildRateProvider(lenderSettings),
            new OriginationFeeCalculator(lenderSettings.FeeSettings),
            lenderSettings.RegistrationFee,
            lenderSettings.PaymentFee);
}
