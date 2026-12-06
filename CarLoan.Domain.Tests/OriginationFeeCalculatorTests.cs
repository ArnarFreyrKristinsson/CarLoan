using CarLoan.Domain.Fees;
using CarLoan.Domain.Models;

namespace CarLoan.Domain.Tests;

public class OriginationFeeCalculatorTests
{
    private static readonly OriginationFeeSettings _defaultSettings = new(
        Tiers:
        [
            new(23, 1.80m),
            new(35, 2.00m),
            new(47, 2.25m),
            new(59, 2.50m),
            new(71, 3.00m),
            new(84, 3.20m)
        ],
        MinimumFee: 18_000m,
        GreenFeeDiscountPercentage: 50m,
        PlugInHybridRateDiscount: 1.00m,
        MinimumContractMonths: 6);

    private readonly OriginationFeeCalculator _calculator = new(_defaultSettings);

    // A 2,000,000 car, so the down payment alone sets the loan amount.
    private static Loan CreateLoan(int loanPeriodInMonths, VehicleCategory category, decimal downPayment = 1_000_000m) =>
        Loans.Create(downPayment: downPayment, loanPeriodInMonths: loanPeriodInMonths, category: category);

    [Fact]
    public void Calculate_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _calculator.Calculate(null!));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenSettingsIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new OriginationFeeCalculator(null!));
    }

    [Theory]
    [InlineData(6, 1.80, 18_000)]
    [InlineData(23, 1.80, 18_000)]
    [InlineData(24, 2.00, 20_000)]
    [InlineData(35, 2.00, 20_000)]
    [InlineData(36, 2.25, 22_500)]
    [InlineData(47, 2.25, 22_500)]
    [InlineData(48, 2.50, 25_000)]
    [InlineData(59, 2.50, 25_000)]
    [InlineData(60, 3.00, 30_000)]
    [InlineData(71, 3.00, 30_000)]
    [InlineData(72, 3.20, 32_000)]
    [InlineData(84, 3.20, 32_000)]
    public void Calculate_AppliesFeeRateForContractLength_WhenVehicleIsPetrolOrDiesel(int loanPeriodInMonths, decimal expectedRate, decimal expectedAmount)
    {
        // The rate of each band on a 1,000,000 loan: 1.80% is 18,000, 2.00% 20,000, 2.25% 22,500, 2.50% 25,000, 3.00% 30,000, 3.20% 32,000.
        var fee = _calculator.Calculate(CreateLoan(loanPeriodInMonths, VehicleCategory.PetrolOrDiesel))!;

        Assert.Equal(expectedRate, fee.EffectiveRate);
        Assert.Equal(expectedAmount, fee.Amount);
    }

    [Fact]
    public void Calculate_AppliesRateOfBandCoveringContractLength_WhenTiersProvidedUnordered()
    {
        var calculator = new OriginationFeeCalculator(
            new OriginationFeeSettings([new FeeTier(84, 3.20m), new FeeTier(23, 1.80m), new FeeTier(47, 2.25m)], 18_000m, 50m, 1.00m, 6));

        Assert.Equal(2.25m, calculator.Calculate(CreateLoan(30, VehicleCategory.PetrolOrDiesel))!.EffectiveRate);
    }

    [Fact]
    public void Calculate_SubtractsOnePercentagePointFromRate_WhenVehicleIsPlugInHybrid()
    {
        var fee = _calculator.Calculate(CreateLoan(84, VehicleCategory.PlugInHybrid))!;

        Assert.Equal(2.20m, fee.EffectiveRate);
        Assert.Equal(22_000m, fee.Amount);
    }

    [Fact]
    public void Calculate_HalvesFeeAmount_WhenVehicleIsElectricOrHydrogen()
    {
        var fee = _calculator.Calculate(CreateLoan(84, VehicleCategory.ElectricOrHydrogen))!;

        Assert.Equal(1.60m, fee.EffectiveRate);
        Assert.Equal(18_000m, fee.Amount);
    }

    [Fact]
    public void Calculate_DoesNotHalveFeeAmount_WhenVehicleIsPlugInHybrid()
    {
        var plugInHybrid = _calculator.Calculate(CreateLoan(84, VehicleCategory.PlugInHybrid))!;
        var green = _calculator.Calculate(CreateLoan(84, VehicleCategory.ElectricOrHydrogen))!;

        Assert.NotEqual(green.EffectiveRate, plugInHybrid.EffectiveRate);
        Assert.Equal(2.20m, plugInHybrid.EffectiveRate);
    }

    [Fact]
    public void Calculate_RaisesFeeToMinimum_WhenDiscountedFeeIsBelowMinimum()
    {
        var fee = _calculator.Calculate(CreateLoan(12, VehicleCategory.PetrolOrDiesel, downPayment: 1_250_000m))!;

        Assert.Equal(18_000m, fee.Amount);
    }

    [Fact]
    public void Calculate_ReportsAmountSaved_WhenDiscountApplied()
    {
        var fee = _calculator.Calculate(CreateLoan(84, VehicleCategory.PlugInHybrid))!;

        Assert.Equal(10_000m, fee.AmountSaved);
    }

    [Fact]
    public void Calculate_ReportsAmountSavedAfterMinimumApplied_WhenMinimumFeeLiftsDiscountedFee()
    {
        var fee = _calculator.Calculate(CreateLoan(84, VehicleCategory.ElectricOrHydrogen))!;

        Assert.Equal(14_000m, fee.AmountSaved);
    }

    [Fact]
    public void Calculate_ReportsNoAmountSaved_WhenNoDiscountApplies()
    {
        var fee = _calculator.Calculate(CreateLoan(84, VehicleCategory.PetrolOrDiesel))!;

        Assert.Equal(0m, fee.AmountSaved);
    }

    [Fact]
    public void Calculate_ReportsNoAmountSaved_WhenMinimumFeeExceedsUndiscountedFee()
    {
        var fee = _calculator.Calculate(CreateLoan(12, VehicleCategory.ElectricOrHydrogen, downPayment: 1_250_000m))!;

        Assert.Equal(0m, fee.AmountSaved);
    }

    [Theory]
    [InlineData(VehicleCategory.PlugInHybrid)]
    [InlineData(VehicleCategory.ElectricOrHydrogen)]
    public void Calculate_ReportsDiscountApplies_WhenVehicleCategoryHasFeeDiscount(VehicleCategory category)
    {
        // F2 for a plug-in hybrid, F1 for a green car.
        Assert.True(_calculator.Calculate(CreateLoan(84, category))!.DiscountApplies);
    }

    [Fact]
    public void Calculate_ReportsNoDiscount_WhenVehicleIsPetrolOrDiesel()
    {
        Assert.False(_calculator.Calculate(CreateLoan(84, VehicleCategory.PetrolOrDiesel))!.DiscountApplies);
    }

    [Fact]
    public void Calculate_ReportsDiscountApplies_WhenMinimumFeeLeavesNothingSaved()
    {
        // F1 and F4: 750,000 × 1.80% = 13,500, halved to 6,750, raised to 18,000; F6 saves 0, yet the discount exists.
        var fee = _calculator.Calculate(CreateLoan(12, VehicleCategory.ElectricOrHydrogen, downPayment: 1_250_000m))!;

        Assert.Equal(0m, fee.AmountSaved);
        Assert.True(fee.DiscountApplies);
    }

    [Theory]
    [InlineData(VehicleCategory.PlugInHybrid)]
    [InlineData(VehicleCategory.ElectricOrHydrogen)]
    public void Calculate_ReportsNoDiscount_WhenLenderSetsNoDiscountForVehicleCategory(VehicleCategory category)
    {
        var calculator = new OriginationFeeCalculator(new OriginationFeeSettings(_defaultSettings.Tiers, 18_000m, 0m, 0m, 6));

        Assert.False(calculator.Calculate(CreateLoan(84, category))!.DiscountApplies);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(85)]
    [InlineData(120)]
    public void Calculate_ReturnsNoFee_WhenContractLengthOutsideSchedule(int loanPeriodInMonths)
    {
        // This schedule runs from 6 to 84 months; there is no fee outside it.
        Assert.Null(_calculator.Calculate(CreateLoan(loanPeriodInMonths, VehicleCategory.PetrolOrDiesel)));
    }

    [Theory]
    [InlineData(12, VehicleCategory.PetrolOrDiesel, 1_250_000)]
    [InlineData(84, VehicleCategory.ElectricOrHydrogen, 1_000_000)]
    public void Calculate_ReportsMinimumFeeApplied_WhenMinimumRaisesFee(int loanPeriodInMonths, VehicleCategory category, decimal downPayment)
    {
        // F4: 750,000 × 1.80% = 13,500; and the lykill.md §6.1 example, 1,000,000 × 3.20% halved by F1 to 16,000.
        var fee = _calculator.Calculate(CreateLoan(loanPeriodInMonths, category, downPayment))!;

        Assert.True(fee.MinimumFeeApplied);
    }

    [Fact]
    public void Calculate_ReportsMinimumFeeNotApplied_WhenFeeAboveMinimum()
    {
        // 1,000,000 × 3.20% = 32,000, above 18,000.
        var fee = _calculator.Calculate(CreateLoan(84, VehicleCategory.PetrolOrDiesel))!;

        Assert.False(fee.MinimumFeeApplied);
    }

    [Fact]
    public void Calculate_ReportsMinimumFeeNotApplied_WhenFeeEqualsMinimum()
    {
        // 1,000,000 × 1.80% = 18,000 exactly: F4 only raises a fee that came out lower.
        var fee = _calculator.Calculate(CreateLoan(12, VehicleCategory.PetrolOrDiesel))!;

        Assert.False(fee.MinimumFeeApplied);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(85)]
    public void FindPricingGap_ReportsScheduledContractLengths_WhenTermOutsideFeeSchedule(int loanPeriodInMonths)
    {
        var gap = _calculator.FindPricingGap(CreateLoan(loanPeriodInMonths, VehicleCategory.PetrolOrDiesel));

        Assert.Equal(new PricingGap(PricingGapCode.OriginationFee, 6m, 84m), gap);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(84)]
    public void FindPricingGap_ReturnsNull_WhenTermWithinFeeSchedule(int loanPeriodInMonths)
    {
        Assert.Null(_calculator.FindPricingGap(CreateLoan(loanPeriodInMonths, VehicleCategory.PetrolOrDiesel)));
    }

    [Fact]
    public void FindPricingGap_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _calculator.FindPricingGap(null!));
    }
}
