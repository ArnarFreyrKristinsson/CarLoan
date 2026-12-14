using FluentAssertions;
namespace CarLoan.Presentation.Tests;

// US-6 AC12: a typed value outside a slider's range is kept, and the slider sits at its nearest end.
public class SliderRangeTests
{
    private static readonly SliderRange _range = new(6m, 84m, 1m, IsDisabled: false);

    [Theory]
    [InlineData(6, 6)]
    [InlineData(60, 60)]
    [InlineData(84, 84)]
    public void ValueOnTrack_IsValue_WhenValueInsideRange(decimal value, decimal expected) =>
        _range.ValueOnTrack(value).Should().Be(expected);

    [Theory]
    [InlineData(5)]
    [InlineData(0)]
    public void ValueOnTrack_IsMinimum_WhenValueBelowRange(decimal value) =>
        _range.ValueOnTrack(value).Should().Be(6m);

    [Theory]
    [InlineData(85)]
    [InlineData(1_200)]
    public void ValueOnTrack_IsMaximum_WhenValueAboveRange(decimal value) =>
        _range.ValueOnTrack(value).Should().Be(84m);

    [Fact]
    public void ValueOnTrack_IsMinimum_WhenFieldEmpty() =>
        _range.ValueOnTrack(null).Should().Be(6m);

    [Theory]
    [InlineData(6, 0)]
    [InlineData(45, 0.5)]
    [InlineData(84, 1)]
    [InlineData(3, 0)]
    [InlineData(100, 1)]
    public void FractionAlong_IsShareOfTrack_WhenRangeHasLength(decimal value, decimal expected) =>
        _range.FractionAlong(value).Should().Be(expected);

    [Fact]
    public void FractionAlong_IsStartOfTrack_WhenRangeHasNoLength() =>
        new SliderRange(150_000m, 150_000m, 10_000m, IsDisabled: true).FractionAlong(1_000_000m).Should().Be(0m);

    // Lender limits whose lowest purchase price is above the price slider's fixed top end leave a
    // bottom end above the top one; the slider then has nothing to slide over.

    [Fact]
    public void Maximum_IsMinimum_WhenGivenTopEndBelowBottomEnd() =>
        new SliderRange(35_000_000m, 30_000_000m, 50_000m, IsDisabled: false).Maximum.Should().Be(35_000_000m);

    [Theory]
    [InlineData(null)]
    [InlineData(5_000_000)]
    [InlineData(40_000_000)]
    public void ValueOnTrack_IsMinimum_WhenGivenTopEndBelowBottomEnd(int? value) =>
        new SliderRange(35_000_000m, 30_000_000m, 50_000m, IsDisabled: false).ValueOnTrack(value).Should().Be(35_000_000m);
}
