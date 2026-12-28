using CarLoan.Domain.Fees;

namespace CarLoan.Domain.Tests;

public class OriginationFeeSettingsTests
{
    private static readonly IReadOnlyList<FeeTier> _defaultTiers = [new(23, 1.80m), new(84, 3.20m)];

    [Fact]
    public void Constructor_ThrowsArgumentNullExceptionNamingTiers_WhenTiersIsNull()
    {
        Assert.Throws<ArgumentNullException>(nameof(OriginationFeeSettings.Tiers), () => new OriginationFeeSettings(null!, 18_000m, 50m, 1.00m, 6));
    }

    [Fact]
    public void Constructor_ThrowsArgumentExceptionNamingTiers_WhenTiersIsEmpty()
    {
        Assert.Throws<ArgumentException>(nameof(OriginationFeeSettings.Tiers), () => new OriginationFeeSettings([], 18_000m, 50m, 1.00m, 6));
    }

    [Fact]
    public void Constructor_ThrowsArgumentExceptionNamingTiers_WhenTiersContainsNullEntry()
    {
        Assert.Throws<ArgumentException>(nameof(OriginationFeeSettings.Tiers), () => new OriginationFeeSettings([new FeeTier(23, 1.80m), null!], 18_000m, 50m, 1.00m, 6));
    }

    [Fact]
    public void Constructor_ThrowsArgumentExceptionNamingTiers_WhenTiersContainsDuplicateContractLengths()
    {
        Assert.Throws<ArgumentException>(nameof(OriginationFeeSettings.Tiers), () =>
            new OriginationFeeSettings([new FeeTier(23, 1.80m), new FeeTier(23, 2.00m)], 18_000m, 50m, 1.00m, 6));
    }

    [Fact]
    public void Constructor_ThrowsArgumentException_WhenOnlySomeTiersShareAContractLength()
    {
        Assert.Throws<ArgumentException>(() =>
            new OriginationFeeSettings([new FeeTier(23, 1.80m), new FeeTier(23, 2.00m), new FeeTier(84, 3.20m)], 18_000m, 50m, 1.00m, 6));
    }

    [Fact]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenMinimumFeeIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new OriginationFeeSettings(_defaultTiers, -1m, 50m, 1.00m, 6));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenGreenFeeDiscountPercentageIsOutsideZeroToHundred(decimal greenFeeDiscountPercentage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new OriginationFeeSettings(_defaultTiers, 18_000m, greenFeeDiscountPercentage, 1.00m, 6));
    }

    [Fact]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenPlugInHybridRateDiscountIsNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new OriginationFeeSettings(_defaultTiers, 18_000m, 50m, -1m, 6));
    }

    [Fact]
    public void Constructor_AcceptsZero_WhenMinimumFeeAndPlugInHybridRateDiscountAreZero()
    {
        var settings = new OriginationFeeSettings(_defaultTiers, 0m, 50m, 0m, 6);

        Assert.Equal(0m, settings.MinimumFee);
        Assert.Equal(0m, settings.PlugInHybridRateDiscount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Constructor_AcceptsGreenFeeDiscountPercentage_WhenAtZeroOrHundred(decimal greenFeeDiscountPercentage)
    {
        var settings = new OriginationFeeSettings(_defaultTiers, 18_000m, greenFeeDiscountPercentage, 1.00m, 6);

        Assert.Equal(greenFeeDiscountPercentage, settings.GreenFeeDiscountPercentage);
    }
}
