using CarLoan.Application.Requests;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LykillPricingTests
{
    private const RequestedCarCondition New = RequestedCarCondition.New;
    private const RequestedCarCondition Used = RequestedCarCondition.Used;
    private const RequestedVehicleCategory Green = RequestedVehicleCategory.ElectricOrHydrogen;

    private readonly IMultiLenderLoanApplicationService _service = Engines.Lykill();

    private static readonly LoanRequest _reference = new(5_000_000m, 1_000_000m, 84, Used, Green, 5);

    private LoanEvaluationOutcome.Evaluated Evaluate(LoanRequest request) => _service.EvaluateLoanRequest(request).Evaluated();

    private LenderLoanEvaluationResult Lykill(LoanRequest request) => _service.EvaluateLoanRequest(request).Lykill();

    [Fact]
    public void EvaluateLoanRequest_ReportsLoanFigures_WhenReferenceExampleRequested()
    {
        Evaluate(_reference).Loan.Should().Be(new LoanFigures(4_000_000m, 80.0m, 20.0m));
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsEveryFigureBehindThePayment_WhenReferenceExampleRequested()
    {
        var lykill = Lykill(_reference);

        lykill.IsAccepted.Should().BeTrue();
        lykill.InterestRate.Should().Be(10.95m);
        lykill.OriginationFee.Should().Be(new OriginationFee(64_000m, 64_000m, 1.60m, false));
        lykill.RegistrationFee.Should().Be(1_500m);
        lykill.Principal.Should().Be(4_065_500m);
        lykill.PaymentFee.Should().Be(120m);
        lykill.MonthlyPayment.Should().Be(69_624.43m);
        lykill.TotalInterest.Should().Be(1_772_872.12m);
        lykill.PricingGaps.Should().BeEmpty();
        lykill.MaximumLoanPeriodInMonths.Should().Be(84);
    }

    [Theory]
    [InlineData(998_500, 80.03, 19.97)]
    [InlineData(999_990, 80.0002, 19.9998)]
    [InlineData(1_002_000, 79.96, 20.04)]
    public void EvaluateLoanRequest_ReportsExactFinancingRatioAndDownPaymentShare_WhenRatioHasMoreDecimals(
        decimal downPayment, decimal expectedRatio, decimal expectedDownPaymentShare)
    {
        var figures = Evaluate(_reference with { DownPayment = downPayment }).Loan;

        figures.FinancingRatio.Should().Be(expectedRatio);
        figures.DownPaymentShare.Should().Be(expectedDownPaymentShare);
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsNoFeeAndNoPayment_WhenTermOutsideFeeSchedule()
    {
        var lykill = Lykill(_reference with { LoanPeriodInMonths = 85 });

        lykill.OriginationFee.Should().BeNull();
        lykill.Principal.Should().BeNull();
        lykill.MonthlyPayment.Should().BeNull();
        lykill.TotalInterest.Should().BeNull();
        lykill.InterestRate.Should().Be(10.95m);
        lykill.RegistrationFee.Should().Be(1_500m);
        lykill.PricingGaps.Should().BeEquivalentTo([new PricingGap(PricingGapCode.OriginationFee, 1m, 84m)]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(84)]
    public void EvaluateLoanRequest_PricesFee_WhenTermAtEitherEndOfFeeSchedule(int months)
    {
        var lykill = Lykill(_reference with { LoanPeriodInMonths = months });

        lykill.OriginationFee.Should().NotBeNull();
        lykill.MonthlyPayment.Should().NotBeNull();
        lykill.PricingGaps.Should().BeEmpty();
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsBothGaps_WhenNeitherRateNorFeeExists()
    {
        var lykill = Lykill(new LoanRequest(5_000_000m, 400_000m, 85, New, Green, 0));

        lykill.PricingGaps.Should().BeEquivalentTo(
        [
            new PricingGap(PricingGapCode.InterestRate, 0m, 90m),
            new PricingGap(PricingGapCode.OriginationFee, 1m, 84m)
        ]);
    }

    [Fact]
    public void EvaluateLoanRequest_PricesDeclinedLoan_WhenTermBelowMinimumButInsideFeeSchedule()
    {
        var lykill = Lykill(_reference with { LoanPeriodInMonths = 5 });

        lykill.IsAccepted.Should().BeFalse();
        lykill.FailedCodes().Should().BeEquivalentTo([LoanRuleCode.MinimumLoanPeriod]);
        lykill.OriginationFee.Should().Be(new OriginationFee(36_000m, 36_000m, 0.90m, false));
        lykill.Principal.Should().Be(4_037_500m);
        lykill.MonthlyPayment.Should().Be(829_859.17m);
        lykill.PricingGaps.Should().BeEmpty();
    }

    [Theory]
    [InlineData(New, 0, 1_000_000, 84)]
    [InlineData(Used, 8, 750_000, 48)]
    [InlineData(Used, 2, 750_000, 72)]
    [InlineData(Used, 8, 1_000_000, 84)]
    [InlineData(Used, 13, 1_000_000, 84)]
    [InlineData(Used, 14, 1_000_000, 72)]
    [InlineData(Used, 12, 750_000, 0)]
    public void EvaluateLoanRequest_ReportsLongestAllowedTerm_WhenTermAndAgeRulesLimitIt(
        RequestedCarCondition condition, int carAge, decimal downPayment, int expectedMonths)
    {
        var lykill = Lykill(_reference with { CarCondition = condition, CarAgeInYears = carAge, DownPayment = downPayment });

        lykill.MaximumLoanPeriodInMonths.Should().Be(expectedMonths);
    }
}
