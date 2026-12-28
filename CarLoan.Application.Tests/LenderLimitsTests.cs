using CarLoan.Application.Requests;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LenderLimitsTests
{
    private static readonly IMultiLenderLoanApplicationService _lykill = Engines.Lykill();

    [Fact]
    public void GetLenderLimits_ReportsLykillsLimits_WhenLykillIsTheLender()
    {
        _lykill.GetLenderLimits().Should().Be(new LenderLimits(900_000m, 150_000m, 6, 84));
    }

    [Fact]
    public void GetLenderLimits_TakesTheStrictestLimitWithinALender_WhenItsRulesOverlap()
    {
        var service = Engines.With(Engines.Lender("LenderA", rules:
        [
            new MinimumLoanAmountValidator(750_000m),
            new MinimumLoanAmountValidator(1_000_000m),
            new MinimumDownPaymentValidator(200_000m),
            new MinimumDownPaymentValidator(150_000m),
            new MinimumLoanPeriodValidator(12),
            new MinimumLoanPeriodValidator(6),
            new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 72, 60)),
            new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 84, 72))
        ]));

        service.GetLenderLimits().Should().Be(new LenderLimits(1_200_000m, 200_000m, 12, 72));
    }

    [Fact]
    public void GetLenderLimits_ReportsTheWellFormedRange_WhenNoLenderRuleSetsALimit()
    {
        var service = Engines.With(Engines.Lender("LenderA", rules: [new MaximumLoanRatioValidator(90m)]), Engines.Lender("LenderB"));

        service.GetLenderLimits().Should().Be(new LenderLimits(1m, 0m, 1, LoanRequestValidator.MaximumLoanPeriodInMonths));
    }

    [Fact]
    public void GetLenderLimits_DoesNotCutOffLenderWithoutALimit_WhenAnotherLenderSetsOne()
    {
        var service = Engines.With(
            Engines.Lender("LenderA", rules:
            [
                new MinimumLoanAmountValidator(750_000m),
                new MinimumDownPaymentValidator(150_000m),
                new MinimumLoanPeriodValidator(6),
                new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 84, 72))
            ]),
            Engines.Lender("LenderB", rules: [new MinimumLoanAmountValidator(1_000_000m)]));

        service.GetLenderLimits().Should().Be(new LenderLimits(900_000m, 0m, 1, LoanRequestValidator.MaximumLoanPeriodInMonths));
    }

    [Fact]
    public void GetLenderLimits_LeavesSomethingToFinance_WhenALenderSetsOnlyADownPaymentMinimum()
    {
        var service = Engines.With(Engines.Lender("LenderA", rules: [new MinimumDownPaymentValidator(150_000m)]));

        service.GetLenderLimits().LowestPurchasePrice.Should().Be(150_001m);
    }

    [Fact]
    public void GetLenderLimits_KeepsTheLendersOwnMinimum_WhenItsLoanMinimumIsBelowOneKrona()
    {
        var service = Engines.With(Engines.Lender("LenderA", rules: [new MinimumLoanAmountValidator(0.5m)]));

        service.GetLenderLimits().LowestPurchasePrice.Should().Be(0.5m);
    }

    [Fact]
    public void GetLenderLimits_ReportsTheWellFormedRange_WhenThereAreNoLenders()
    {
        Engines.With().GetLenderLimits()
            .Should().Be(new LenderLimits(1m, 0m, 1, LoanRequestValidator.MaximumLoanPeriodInMonths));
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(5_000_000)]
    [InlineData(1_000_000_000_000)]
    public void IsValidPurchasePrice_ReturnsTrue_WhenPriceIsWithinRequestBounds(decimal purchasePrice)
    {
        _lykill.IsValidPurchasePrice(purchasePrice).Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1_000_000_000_000.01)]
    public void IsValidPurchasePrice_ReturnsFalse_WhenPriceIsAPurchasePriceInputError(decimal purchasePrice)
    {
        _lykill.IsValidPurchasePrice(purchasePrice).Should().BeFalse();
    }
}
