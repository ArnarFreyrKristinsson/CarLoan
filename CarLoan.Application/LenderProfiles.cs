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

    /// <summary>
    /// Sets up every lender the engine compares, so a new one joins by adding its settings file.
    /// </summary>
    public static IReadOnlyDictionary<string, LenderProfile> Build()
    {
        var assembly = typeof(LenderProfiles).Assembly;

        return SettingsResourceNames(assembly.GetManifestResourceNames())
            .Select(name => CreateStandardProfile(LoadSettings(assembly.GetManifestResourceStream(name)!, name)))
            .ToDictionary(profile => profile.Name);
    }

    /// <summary>
    /// Picks out the lender settings among the files shipped with the engine, in an order that keeps
    /// lenders listed the same way every time.
    /// </summary>
    internal static IEnumerable<string> SettingsResourceNames(IEnumerable<string> resourceNames) =>
        resourceNames
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal) && name.EndsWith(ResourceSuffix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

    /// <summary>
    /// Loads one lender's published terms, the source of every limit, rate and fee the engine uses for it.
    /// </summary>
    private static LenderSettings LoadSettings(Stream resource, string resourceName)
    {
        using (resource)
            return LenderSettingsReader.Read<LenderSettings>(resource, resourceName);
    }

    /// <summary>
    /// Lists the conditions a loan has to meet at a lender, so lenders with the same kinds of rules differ
    /// only in their numbers.
    /// </summary>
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

    /// <summary>
    /// Gives a lender its interest rates, with green cars priced apart from all others.
    /// </summary>
    private static LoanInterestRateProvider BuildRateProvider(LenderSettings lenderSettings) =>
        new(new RateTable(lenderSettings.GeneralRateTiers),
            new RateTable(lenderSettings.GreenRateTiers));

    /// <summary>
    /// Turns a lender's settings into the rules and prices that loans are checked and priced with.
    /// </summary>
    private static LenderProfile CreateStandardProfile(LenderSettings lenderSettings) =>
        new(lenderSettings.Name,
            [.. StandardRules(lenderSettings)],
            BuildRateProvider(lenderSettings),
            new OriginationFeeCalculator(lenderSettings.FeeSettings),
            lenderSettings.RegistrationFee,
            lenderSettings.PaymentFee);
}
