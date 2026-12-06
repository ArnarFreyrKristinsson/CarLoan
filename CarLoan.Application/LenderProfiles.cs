using CarLoan.Application.Lenders;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;

namespace CarLoan.Application;

public static class LenderProfiles
{
    private const string ResourcePrefix = "Lenders.";
    private const string ResourceSuffix = ".json";

    // docs/architecture.md: a new lender is a new settings file, so every embedded one is read.
    public static IReadOnlyDictionary<string, LenderProfile> Build()
    {
        var assembly = typeof(LenderProfiles).Assembly;

        return SettingsResourceNames(assembly.GetManifestResourceNames())
            .Select(name => CreateStandardProfile(LoadSettings(assembly.GetManifestResourceStream(name)!, name)))
            .ToDictionary(profile => profile.Name);
    }

    internal static IEnumerable<string> SettingsResourceNames(IEnumerable<string> resourceNames) =>
        resourceNames
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal) && name.EndsWith(ResourceSuffix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

    private static LenderSettings LoadSettings(Stream resource, string resourceName)
    {
        using (resource)
            return LenderSettingsReader.Read<LenderSettings>(resource, resourceName);
    }

    private static IEnumerable<ILoanRule> StandardRules(LenderSettings lenderSettings) =>
    [
        new MinimumLoanAmountValidator(lenderSettings.MinAmount),
        new MaximumLoanAmountValidator(lenderSettings.MaxAmount),
        new MinimumLoanPeriodValidator(lenderSettings.MinPeriod),
        new MinimumDownPaymentValidator(lenderSettings.MinDownPayment),
        new MaximumLoanRatioValidator(lenderSettings.MaxLoanRatio),
        new MaximumLoanPeriodValidator(lenderSettings.PeriodLimits),
        new CarAgeValidator(lenderSettings.CarAgeLimits, lenderSettings.PeriodLimits)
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
