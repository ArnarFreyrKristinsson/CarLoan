using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LenderProfilesTests
{
    private static Loan CreateLoan(decimal downPayment, VehicleCategory category) =>
        new(new LoanTerms(2_000_000m, downPayment, 84, 0m), new Car(CarCondition.New, category, 0));

    [Fact]
    public void Build_ReturnsConfiguredLykillProfile_WhenCalled()
    {
        var profiles = LenderProfiles.Build();

        var lykill = profiles["Lykill"];

        Assert.Equal("Lykill", lykill.Name);
        lykill.Rules.Select(rule => rule.GetType()).Should().Equal(
            typeof(MinimumLoanAmountValidator),
            typeof(MaximumLoanAmountValidator),
            typeof(MinimumLoanPeriodValidator),
            typeof(MinimumDownPaymentValidator),
            typeof(MaximumLoanRatioValidator),
            typeof(MaximumLoanPeriodValidator),
            typeof(CarAgeValidator));
    }

    [Fact]
    public void Build_ConfiguresRegistrationFee_WhenCalled()
    {
        // lykill.md RF1: an electronic registration fee of 1,500 kr.
        LenderProfiles.Build()["Lykill"].RegistrationFee.Should().Be(1_500m);
    }

    [Fact]
    public void Build_ConfiguresPaymentFee_WhenCalled()
    {
        // lykill.md P6: a payment fee of 120 kr. per instalment by direct debit.
        LenderProfiles.Build()["Lykill"].PaymentFee.Should().Be(120m);
    }

    [Theory]
    [InlineData(1_000_000, 10.60)]
    [InlineData(600_000, 11.45)]
    [InlineData(400_000, 11.65)]
    [InlineData(200_000, 12.45)]
    public void Build_ConfiguresGeneralRateTable_WhenVehicleIsPetrolOrDiesel(decimal downPayment, decimal expectedRate)
    {
        var lykill = LenderProfiles.Build()["Lykill"];

        Assert.Equal(expectedRate, lykill.RateProvider.GetInterestRate(CreateLoan(downPayment, VehicleCategory.PetrolOrDiesel)));
    }

    [Theory]
    [InlineData(1_000_000, 9.90)]
    [InlineData(600_000, 10.75)]
    [InlineData(400_000, 10.95)]
    [InlineData(200_000, 11.75)]
    public void Build_ConfiguresGreenRateTable_WhenVehicleIsElectricOrHydrogen(decimal downPayment, decimal expectedRate)
    {
        var lykill = LenderProfiles.Build()["Lykill"];

        Assert.Equal(expectedRate, lykill.RateProvider.GetInterestRate(CreateLoan(downPayment, VehicleCategory.ElectricOrHydrogen)));
    }

    [Theory]
    [InlineData(VehicleCategory.PetrolOrDiesel, 3.20)]
    [InlineData(VehicleCategory.PlugInHybrid, 2.20)]
    [InlineData(VehicleCategory.ElectricOrHydrogen, 1.60)]
    public void Build_ConfiguresOriginationFeeSchedule_WhenLongestContractLengthUsed(VehicleCategory category, decimal expectedRate)
    {
        var lykill = LenderProfiles.Build()["Lykill"];

        Assert.Equal(expectedRate, lykill.FeeCalculator.Calculate(CreateLoan(1_000_000m, category))!.EffectiveRate);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(85)]
    public void Build_ConfiguresFeeScheduleFromOneToEightyFourMonths_WhenTermOutsideIt(int months)
    {
        // lykill.md §6: FR1 starts at 1 month, FR6 ends at 84.
        var lykill = LenderProfiles.Build()["Lykill"];
        var loan = new Loan(new LoanTerms(2_000_000m, 1_000_000m, months, 0m), new Car(CarCondition.New, VehicleCategory.PetrolOrDiesel, 0));

        lykill.FeeCalculator.FindPricingGap(loan).Should().Be(new PricingGap(PricingGapCode.OriginationFee, 1m, 84m));
    }
}
