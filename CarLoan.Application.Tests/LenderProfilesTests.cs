using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LenderProfilesTests
{
    private static readonly LenderProfile _lykill = LenderProfiles.Build()["Lykill"];

    private static Loan CreateLoan(decimal downPayment, VehicleCategory category, int loanPeriodInMonths = 84) =>
        new(new LoanTerms(2_000_000m, downPayment, loanPeriodInMonths), new Car(CarCondition.New, category, 0));

    [Fact]
    public void Build_KeysEachProfileByItsName_WhenLenderSettingsAreEmbedded()
    {
        LenderProfiles.Build().Should().AllSatisfy(entry => entry.Value.Name.Should().Be(entry.Key));
    }

    [Fact]
    public void SettingsResourceNames_KeepsOnlyLenderSettings_WhenOtherResourcesAreEmbedded()
    {
        // Embedded settings are named Lenders.<file>.json (the csproj's LogicalName).
        string[] resourceNames = ["Other.a.json", "Lenders.b.txt", "Lenders.c.json", "CarLoan.Application.Lenders.d.json"];

        LenderProfiles.SettingsResourceNames(resourceNames).Should().Equal("Lenders.c.json");
    }

    [Fact]
    public void SettingsResourceNames_ReadsEveryLenderInOrdinalOrder_WhenSeveralAreEmbedded()
    {
        // Ordinal order puts upper case first, so the order is the same whatever the culture.
        string[] resourceNames = ["Lenders.b.json", "Lenders.a.json", "Lenders.B.json"];

        LenderProfiles.SettingsResourceNames(resourceNames).Should().Equal("Lenders.B.json", "Lenders.a.json", "Lenders.b.json");
    }

    [Fact]
    public void Build_GivesLykillTheStandardRules_WhenLykillSettingsLoaded()
    {
        _lykill.Rules.Select(rule => rule.GetType()).Should().Equal(
            typeof(MinimumLoanAmountValidator),
            typeof(MaximumLoanAmountValidator),
            typeof(MinimumLoanPeriodValidator),
            typeof(MinimumDownPaymentValidator),
            typeof(MaximumLoanRatioValidator),
            typeof(MaximumLoanPeriodValidator),
            typeof(CarAgeValidator));
    }

    [Fact]
    public void Build_ConfiguresLykillsRegistrationFee_WhenLykillSettingsLoaded()
    {
        // lykill.md RF1: an electronic registration fee of 1,500 kr.
        _lykill.RegistrationFee.Should().Be(1_500m);
    }

    [Fact]
    public void Build_ConfiguresLykillsPaymentFee_WhenLykillSettingsLoaded()
    {
        // lykill.md P6: a payment fee of 120 kr. per instalment by direct debit.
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
        // lykill.md §6: FR1 starts at 1 month, FR6 ends at 84.
        _lykill.FeeCalculator.FindPricingGap(CreateLoan(1_000_000m, VehicleCategory.PetrolOrDiesel, months))
            .Should().Be(new PricingGap(PricingGapCode.OriginationFee, 1m, 84m));
    }
}
