using CarLoan.Application;
using FluentAssertions;

namespace CarLoan.Presentation.Tests;

// docs/api-contract.md, LoanFigures, and "Language and display" 4–5: the ratio rounds up and the
// share down, to one decimal, so the ratio never shows on the wrong side of a limit and the two
// still add up to 100.
public class ShownShareTests
{
    [Theory]
    [InlineData(80.03, 80.1)]
    [InlineData(79.96, 80.0)]
    [InlineData(80.0, 80.0)]
    [InlineData(80.01, 80.1)]
    [InlineData(0, 0)]
    [InlineData(100, 100)]
    public void FinancingRatio_RoundsUpToOneDecimal_WhenRatioIsExact(decimal exact, decimal expected) =>
        ShownShare.FinancingRatio(Figures(exact)).Should().Be(expected);

    [Theory]
    [InlineData(80.03, 19.9)]
    [InlineData(79.96, 20.0)]
    [InlineData(80.0, 20.0)]
    [InlineData(80.01, 19.9)]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    public void DownPaymentShare_IsHundredMinusShownRatio_WhenRatioIsExact(decimal exactRatio, decimal expected) =>
        ShownShare.DownPaymentShare(Figures(exactRatio)).Should().Be(expected);

    [Fact]
    public void FinancingRatio_Throws_WhenNoFigures() =>
        FluentActions.Invoking(() => ShownShare.FinancingRatio(null!)).Should().Throw<ArgumentNullException>();

    [Fact]
    public void DownPaymentShare_Throws_WhenNoFigures() =>
        FluentActions.Invoking(() => ShownShare.DownPaymentShare(null!)).Should().Throw<ArgumentNullException>();

    private static LoanFigures Figures(decimal exactRatio) => new(0m, exactRatio, 100m - exactRatio);
}
