using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LenderProfilesTests
{
    private static readonly LenderProfile _lykill = LenderProfiles.Build()["Lykill"];

    private static Loan CreateLoan(decimal downPayment, VehicleCategory category, int loanPeriodInMonths = 84) =>
        new(new LoanTerms(2_000_000m, downPayment, loanPeriodInMonths), new Car(CarCondition.New, category, 0));

    public static TheoryData<string, int> UsedCarsAboveCarAgeThreshold
    {
        get
        {
            var cars = new TheoryData<string, int>();

            foreach (string lender in LenderProfiles.Build().Keys)
                foreach (int carAge in new[] { 8, 15, 20 })
                    cars.Add(lender, carAge);

            return cars;
        }
    }

    [Theory]
    [MemberData(nameof(UsedCarsAboveCarAgeThreshold))]
    public void Build_ReportsLendersOwnLongestTermAtCarAgeThreshold_WhenUsedCarAboveThresholdFailsCarAge(string lender, int carAge)
    {
        const decimal purchasePrice = 5_000_000m;
        var profile = LenderProfiles.Build()[lender];
        var car = new Car(CarCondition.Used, VehicleCategory.PetrolOrDiesel, carAge);

        var carAgeRule = profile.Validator.Validate(new Loan(new LoanTerms(purchasePrice, 0m, 120), car))
            .Single(rule => rule.Code == LoanRuleCode.CarAge);
        carAgeRule.IsValid.Should().BeFalse();

        decimal threshold = carAgeRule.Parameters![LoanRuleParameter.LoanRatioThreshold];
        var atThreshold = new Loan(new LoanTerms(purchasePrice, purchasePrice * (100m - threshold) / 100m, 120), car);

        carAgeRule.Parameters[LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold]
            .Should().Be(profile.MaximumLoanPeriodInMonths(atThreshold));
    }

    [Fact]
    public void SettingsResourceNames_KeepsOnlyLenderSettings_WhenOtherResourcesAreEmbedded()
    {
        string[] resourceNames = ["Other.a.json", "Lenders.b.txt", "Lenders.c.json", "CarLoan.Application.Lenders.d.json"];

        LenderProfiles.SettingsResourceNames(resourceNames).Should().Equal("Lenders.c.json");
    }

    [Fact]
    public void SettingsResourceNames_ReadsEveryLenderInOrdinalOrder_WhenSeveralAreEmbedded()
    {
        string[] resourceNames = ["Lenders.b.json", "Lenders.a.json", "Lenders.B.json"];

        LenderProfiles.SettingsResourceNames(resourceNames).Should().Equal("Lenders.B.json", "Lenders.a.json", "Lenders.b.json");
    }

    [Fact]
    public void Build_ConfiguresLykillsRegistrationFee_WhenLykillSettingsLoaded()
    {
        _lykill.RegistrationFee.Should().Be(1_500m);
    }

    [Fact]
    public void Build_ConfiguresLykillsPaymentFee_WhenLykillSettingsLoaded()
    {
        _lykill.PaymentFee.Should().Be(120m);
    }

    [Theory]
    [InlineData(1_000_000, 10.60)]
    [InlineData(600_000, 11.45)]
    [InlineData(400_000, 11.65)]
    [InlineData(200_000, 12.45)]
    public void Build_ConfiguresGeneralRateTable_WhenVehicleIsPetrolOrDiesel(decimal downPayment, decimal expectedRate)
    {
        Assert.Equal(expectedRate, _lykill.RateProvider.GetInterestRate(CreateLoan(downPayment, VehicleCategory.PetrolOrDiesel)));
    }

    [Theory]
    [InlineData(1_000_000, 9.90)]
    [InlineData(600_000, 10.75)]
    [InlineData(400_000, 10.95)]
    [InlineData(200_000, 11.75)]
    public void Build_ConfiguresGreenRateTable_WhenVehicleIsElectricOrHydrogen(decimal downPayment, decimal expectedRate)
    {
        Assert.Equal(expectedRate, _lykill.RateProvider.GetInterestRate(CreateLoan(downPayment, VehicleCategory.ElectricOrHydrogen)));
    }

    [Theory]
    [InlineData(VehicleCategory.PetrolOrDiesel, 3.20)]
    [InlineData(VehicleCategory.PlugInHybrid, 2.20)]
    [InlineData(VehicleCategory.ElectricOrHydrogen, 1.60)]
    public void Build_ConfiguresOriginationFeeSchedule_WhenLongestContractLengthUsed(VehicleCategory category, decimal expectedRate)
    {
        Assert.Equal(expectedRate, _lykill.FeeCalculator.Calculate(CreateLoan(1_000_000m, category))!.EffectiveRate);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(85)]
    public void Build_ConfiguresFeeScheduleFromOneToEightyFourMonths_WhenTermOutsideIt(int months)
    {
        _lykill.FeeCalculator.FindPricingGap(CreateLoan(1_000_000m, VehicleCategory.PetrolOrDiesel, months))
            .Should().Be(new PricingGap(PricingGapCode.OriginationFee, 1m, 84m));
    }
}
