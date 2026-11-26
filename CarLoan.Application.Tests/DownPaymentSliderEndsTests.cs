using CarLoan.Application.Requests;
using CarLoan.Domain.Calculators;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

/// <summary>
/// The down payment slider's ends, US-6 AC6: from the lowest down payment a lender accepts (Lykill's
/// A2, 150.000 kr.), in steps of 10.000 kr., to 97% of the purchase price rounded down to a whole
/// step, and no top end when the slider would have no range.
/// </summary>
public class DownPaymentSliderEndsTests
{
    private static readonly MultiLenderLoanApplicationService _lykill = new(new LoanCalculator(), LenderProfiles.Build());

    private static LenderProfile Lender(string name, params ILoanRule[] rules) =>
        new(name,
            rules,
            new LoanInterestRateProvider(new RateTable([new RateTier(90m, 10.00m)]), new RateTable([new RateTier(90m, 9.30m)])),
            new OriginationFeeCalculator(new OriginationFeeSettings([new FeeTier(84, 3.20m)], 18_000m, 50m, 1.00m, 6)),
            0m,
            0m);

    private static MultiLenderLoanApplicationService Service(params LenderProfile[] lenders) =>
        new(new LoanCalculator(), lenders.ToDictionary(lender => lender.Name));

    [Fact]
    public void Step_IsTenThousandKronur_ForTheDownPaymentSlider()
    {
        DownPaymentSliderEnds.Step.Should().Be(10_000);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(5_000_000.0)]
    public void CalculateDownPaymentSliderEnds_StartsAtLykillsMinimumDownPayment_WhenLykillIsTheLender(double? purchasePrice)
    {
        // A2: the down payment is at least 150.000 kr., whatever the price, or with none yet.
        _lykill.CalculateDownPaymentSliderEnds((decimal?)purchasePrice).Minimum.Should().Be(150_000m);
    }

    [Fact]
    public void CalculateDownPaymentSliderEnds_StartsAtTheLowestMinimum_WhenLendersSetDifferentMinimums()
    {
        var service = Service(
            Lender("LenderA", new MinimumDownPaymentValidator(150_000m)),
            Lender("LenderB", new MinimumDownPaymentValidator(100_000m), new MinimumLoanPeriodValidator(6)),
            Lender("LenderC", new MinimumLoanPeriodValidator(6), new MinimumDownPaymentValidator(250_000m)));

        service.CalculateDownPaymentSliderEnds(5_000_000m).Minimum.Should().Be(100_000m);
    }

    [Fact]
    public void CalculateDownPaymentSliderEnds_StartsAtZero_WhenNoLenderSetsAMinimumDownPayment()
    {
        var service = Service(Lender("LenderA", new MinimumLoanPeriodValidator(6)), Lender("LenderB"));

        service.CalculateDownPaymentSliderEnds(5_000_000m).Minimum.Should().Be(0m);
    }

    [Theory]
    [InlineData(5_000_000, 4_850_000)]
    [InlineData(1_000_000, 970_000)]
    [InlineData(30_000_000, 29_100_000)]
    [InlineData(1_000_000_000_000, 970_000_000_000)]
    public void CalculateDownPaymentSliderEnds_EndsAtNinetySevenPercentOfThePrice_WhenThatIsAWholeStep(decimal purchasePrice, decimal expected)
    {
        _lykill.CalculateDownPaymentSliderEnds(purchasePrice).Maximum.Should().Be(expected);
    }

    [Theory]
    [InlineData(5_050_000, 4_890_000)]
    [InlineData(4_900_000, 4_750_000)]
    [InlineData(999_999, 960_000)]
    [InlineData(164_949, 160_000)]
    public void CalculateDownPaymentSliderEnds_RoundsTheTopEndDownToAWholeStep_WhenNinetySevenPercentFallsBetweenSteps(decimal purchasePrice, decimal expected)
    {
        _lykill.CalculateDownPaymentSliderEnds(purchasePrice).Maximum.Should().Be(expected);
    }

    [Theory]
    [InlineData(164_948)]
    [InlineData(154_640)]
    [InlineData(154_639)]
    [InlineData(0.01)]
    public void CalculateDownPaymentSliderEnds_HasNoTopEnd_WhenItWouldNotBeAboveTheMinimum(decimal purchasePrice)
    {
        // 164.948 kr. and 154.640 kr. end exactly at 150.000 kr.; 154.639 kr. and 0,01 kr. below it.
        _lykill.CalculateDownPaymentSliderEnds(purchasePrice).Should().Be(new DownPaymentSliderEnds(150_000m, null));
    }

    [Theory]
    [InlineData(10_310, 10_000.0)]
    [InlineData(10_309, null)]
    public void CalculateDownPaymentSliderEnds_ComparesTheTopEndWithTheLendersMinimum_WhenNoLenderSetsOne(decimal purchasePrice, double? expected)
    {
        // With no minimum the slider starts at 0, so any whole step above 0 is a top end.
        var service = Service(Lender("LenderA"));

        service.CalculateDownPaymentSliderEnds(purchasePrice).Maximum.Should().Be((decimal?)expected);
    }

    [Fact]
    public void CalculateDownPaymentSliderEnds_HasNoTopEnd_WhenThereIsNoPrice()
    {
        _lykill.CalculateDownPaymentSliderEnds(null).Should().Be(new DownPaymentSliderEnds(150_000m, null));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-5_000_000)]
    [InlineData(1_000_000_000_000.01)]
    public void CalculateDownPaymentSliderEnds_HasNoTopEnd_WhenThePriceIsAnInputError(decimal purchasePrice)
    {
        // The same price in a request is a PurchasePrice input error.
        LoanRequestValidator.ValidatePurchasePrice(purchasePrice).Should().NotBeNull();

        _lykill.CalculateDownPaymentSliderEnds(purchasePrice).Should().Be(new DownPaymentSliderEnds(150_000m, null));
    }
}
