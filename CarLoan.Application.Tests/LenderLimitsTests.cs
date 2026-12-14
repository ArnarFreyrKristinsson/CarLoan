using CarLoan.Application.Requests;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

/// <summary>
/// The lender limits a screen bounds its sliders with (US-6 AC5–AC7), each taken across every lender
/// so a slider never cuts off a loan some lender would make, and whether a price is well formed.
/// </summary>
public class LenderLimitsTests
{
    private static readonly IMultiLenderLoanApplicationService _lykill = Engines.Lykill();

    [Fact]
    public void GetLenderLimits_ReportsLykillsLimits_WhenLykillIsTheLender()
    {
        // A1 + A2: 750,000 + 150,000 = 900,000. A2: 150,000. T4: 6 months. T1/T2: 84 months.
        _lykill.GetLenderLimits().Should().Be(new LenderLimits(900_000m, 150_000m, 6, 84));
    }

    [Fact]
    public void GetLenderLimits_TakesTheWidestLimitAcrossLenders_WhenLendersSetDifferentLimits()
    {
        var service = Engines.With(
            Engines.Lender("LenderA", rules:
            [
                new MinimumLoanAmountValidator(750_000m),
                new MinimumDownPaymentValidator(150_000m),
                new MinimumLoanPeriodValidator(6),
                new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 84, 72))
            ]),
            Engines.Lender("LenderB", rules:
            [
                new MinimumLoanAmountValidator(500_000m),
                new MinimumDownPaymentValidator(300_000m),
                new MinimumLoanPeriodValidator(12),
                new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 96, 72))
            ]),
            Engines.Lender("LenderC", rules:
            [
                new MinimumLoanAmountValidator(1_000_000m),
                new MinimumDownPaymentValidator(100_000m),
                new MinimumLoanPeriodValidator(3),
                new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 60, 48))
            ]));

        // Lowest price: A 900,000, B 800,000, C 1,100,000. Lowest down payment: C's 100,000.
        // Shortest term: C's 3 months. Longest term: B's 96 months.
        service.GetLenderLimits().Should().Be(new LenderLimits(800_000m, 100_000m, 3, 96));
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

        // The lender lends only where every rule passes: at least 1,000,000 and 200,000 down
        // (1,200,000 at the lowest), at least 12 months, at most 72.
        service.GetLenderLimits().Should().Be(new LenderLimits(1_200_000m, 200_000m, 12, 72));
    }

    [Fact]
    public void GetLenderLimits_ReportsTheWellFormedRange_WhenNoLenderRuleSetsALimit()
    {
        // Owner decision: no amount rule leaves any price a request may have, from 1 kr (the smallest
        // whole price that is not a PurchasePrice input error), and no down payment. No term rule:
        // 1 to LoanRequestValidator.MaximumLoanPeriodInMonths months.
        var service = Engines.With(Engines.Lender("LenderA", rules: [new MaximumLoanRatioValidator(90m)]), Engines.Lender("LenderB"));

        service.GetLenderLimits().Should().Be(new LenderLimits(1m, 0m, 1, LoanRequestValidator.MaximumLoanPeriodInMonths));
    }

    [Fact]
    public void GetLenderLimits_DoesNotCutOffLenderWithoutALimit_WhenAnotherLenderSetsOne()
    {
        // LenderB lends with no down payment and on any term, so the limits leave room for it.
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
        // The down payment is at least 150,000 and less than the price, so the lowest whole price
        // with a loan left is 150,001, not 150,000.
        var service = Engines.With(Engines.Lender("LenderA", rules: [new MinimumDownPaymentValidator(150_000m)]));

        service.GetLenderLimits().LowestPurchasePrice.Should().Be(150_001m);
    }

    [Fact]
    public void GetLenderLimits_KeepsTheLendersOwnMinimum_WhenItsLoanMinimumIsBelowOneKrona()
    {
        // The 1 kr stands in only for a lender with no loan minimum; this lender lends from 0.50.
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
        // docs/api-contract.md, Input errors: MustBePositive at 0 or less, TooLarge above 10¹² kr.
        _lykill.IsValidPurchasePrice(purchasePrice).Should().BeFalse();
    }
}
