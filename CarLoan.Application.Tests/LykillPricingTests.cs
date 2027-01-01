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
