using CarLoan.Domain.Providers;

namespace CarLoan.Domain.Tests;

public class RateTierTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenMaximumFinancingRatioIsZeroOrNegative(decimal maximumFinancingRatio)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateTier(maximumFinancingRatio, 12.20m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-12.20)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenInterestRateIsZeroOrNegative(decimal interestRate)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateTier(90m, interestRate));
    }
}
