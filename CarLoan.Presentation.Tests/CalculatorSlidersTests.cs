using FluentAssertions;
namespace CarLoan.Presentation.Tests;

// US-6 AC5–AC7: the price and term sliders' ends come from the lenders' limits
// (docs/api-contract.md, GetLenderLimits), the price slider's top end and every step are the
// screen's own, and the down payment slider runs to 97% of the price, rounded down to its step.
public class CalculatorSlidersTests
{
    private readonly CalculatorSliders _sliders = new(Engines.Lykill());

    [Fact]
    public void Price_RunsFromLowestLoanablePriceToThirtyMillionInFiftyThousands_WhenLykill() =>
        _sliders.Price.Should().Be(new SliderRange(900_000m, 30_000_000m, 50_000m, IsDisabled: false));

    [Fact]
    public void Term_RunsFromShortestToLongestTermInMonths_WhenLykill() =>
        _sliders.Term.Should().Be(new SliderRange(6m, 84m, 1m, IsDisabled: false));

    [Theory]
    [InlineData(5_000_000, 4_850_000)]
    [InlineData(5_050_000, 4_890_000)]
    [InlineData(30_000_000, 29_100_000)]
    public void DownPayment_RunsFromMinimumDownPaymentToNinetySevenPercentInWholeSteps_WhenPriceIsValid(decimal price, decimal expectedTop) =>
        _sliders.DownPaymentFor(price).Should().Be(new SliderRange(150_000m, expectedTop, 10_000m, IsDisabled: false));

    [Fact]
    public void DownPayment_HasRange_WhenTopEndJustAboveMinimum() =>
        _sliders.DownPaymentFor(164_949m).Should().Be(new SliderRange(150_000m, 160_000m, 10_000m, IsDisabled: false));

    [Theory]
    [InlineData(164_948)]
    [InlineData(150_000)]
    [InlineData(1)]
    public void DownPayment_IsDisabledAtMinimum_WhenTopEndNotAboveMinimum(decimal price) =>
        _sliders.DownPaymentFor(price).Should().Be(Disabled);

    [Theory]
    [InlineData(0)]
    [InlineData(1_000_000_000_001)]
    public void DownPayment_IsDisabledAtMinimum_WhenPriceIsInputError(decimal price) =>
        _sliders.DownPaymentFor(price).Should().Be(Disabled);

    [Fact]
    public void DownPayment_IsDisabledAtMinimum_WhenNoPrice() =>
        _sliders.DownPaymentFor(null).Should().Be(Disabled);

    [Fact]
    public void Constructor_Throws_WhenNoEngine() =>
        FluentActions.Invoking(() => new CalculatorSliders(null!)).Should().Throw<ArgumentNullException>();

    private static SliderRange Disabled => new(150_000m, 150_000m, 10_000m, IsDisabled: true);
}
