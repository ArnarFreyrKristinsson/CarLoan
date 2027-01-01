using CarLoan.Domain.Fees;

namespace CarLoan.Domain.Tests;

public class FeeTierTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-23)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenMaximumContractMonthsIsZeroOrNegative(int maximumContractMonths)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeeTier(maximumContractMonths, 1.80m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1.80)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenFeeRateIsZeroOrNegative(decimal feeRate)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeeTier(23, feeRate));
    }
}
