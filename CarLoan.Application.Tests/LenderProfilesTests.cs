using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LenderProfilesTests
{
    private static readonly LenderProfile _lykill = LenderProfiles.Build()["Lykill"];

    private static Loan CreateLoan(decimal downPayment, VehicleCategory category, int loanPeriodInMonths = 84) =>
        new(new LoanTerms(2_000_000m, downPayment, loanPeriodInMonths), new Car(CarCondition.New, category, 0));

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
}
