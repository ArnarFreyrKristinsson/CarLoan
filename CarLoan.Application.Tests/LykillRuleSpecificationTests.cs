using CarLoan.Application.Requests;
using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LykillRuleSpecificationTests
{
    private readonly IMultiLenderLoanApplicationService _service = Engines.Lykill();

    private LenderLoanEvaluationResult Evaluate(LoanRequest request) => _service.EvaluateLoanRequest(request).Lykill();

    [Fact]
    public void EvaluateLoanRequest_PricesPlugInHybridOnGeneralSchedule_WhenNewPlugInHybridWithinEveryRule()
    {
        var request = new LoanRequest(
            4_000_000m, 800_000m, 60, RequestedCarCondition.New, RequestedVehicleCategory.PlugInHybrid, 0);

        var result = Evaluate(request);

        result.ValidationResults.Should().OnlyContain(rule => rule.IsValid);
        result.InterestRate.Should().Be(11.65m);
        result.OriginationFee!.EffectiveRate.Should().Be(2.00m);
        result.OriginationFee!.Amount.Should().Be(64_000m);
        result.OriginationFee!.AmountSaved.Should().Be(32_000m);
        result.MonthlyPayment.Should().Be(72_183.01m);
    }

    [Fact]
    public void EvaluateLoanRequest_FailsTermAndCarAgeRules_WhenUsedCarAboveEightyPercentRunsFullTerm()
    {
        var request = new LoanRequest(
            4_000_000m, 600_000m, 84, RequestedCarCondition.Used, RequestedVehicleCategory.PetrolOrDiesel, 6);

        var result = Evaluate(request);

        result.FailedCodes().Should().BeEquivalentTo([LoanRuleCode.MaximumLoanPeriod, LoanRuleCode.CarAge]);
    }

    [Fact]
    public void EvaluateLoanRequest_FailsLoanRatioAndTermRules_WhenUsedCarAboveNinetyPercentRunsFullTerm()
    {
        var request = new LoanRequest(
            4_000_000m, 200_000m, 84, RequestedCarCondition.Used, RequestedVehicleCategory.PetrolOrDiesel, 0);

        var result = Evaluate(request);

        result.FailedCodes().Should().BeEquivalentTo([LoanRuleCode.MaximumLoanRatio, LoanRuleCode.MaximumLoanPeriod]);
    }

    [Fact]
    public void EvaluateLoanRequest_FailsAmountAndDownPaymentRules_WhenLoanIsBelowBothMinimums()
    {
        var request = new LoanRequest(
            800_000m, 100_000m, 36, RequestedCarCondition.New, RequestedVehicleCategory.PetrolOrDiesel, 0);

        var result = Evaluate(request);

        result.FailedCodes().Should().BeEquivalentTo([LoanRuleCode.MinimumLoanAmount, LoanRuleCode.MinimumDownPayment]);
    }

    [Fact]
    public void EvaluateLoanRequest_RaisesFeeToMinimum_WhenComputedFeeIsBelowEighteenThousand()
    {
        var request = new LoanRequest(
            1_000_000m, 250_000m, 12, RequestedCarCondition.New, RequestedVehicleCategory.PetrolOrDiesel, 0);

        var result = Evaluate(request);

        result.ValidationResults.Should().OnlyContain(rule => rule.IsValid);
        result.OriginationFee!.Amount.Should().Be(18_000m);
        result.OriginationFee!.AmountSaved.Should().Be(0m);
    }

    [Fact]
    public void EvaluateLoanRequest_MatchesLykillsOwnPrincipal_WhenPetrolCarAtEightyPercentOverEightyFourMonths()
    {
        var request = new LoanRequest(
            2_500_000m, 500_000m, 84, RequestedCarCondition.New, RequestedVehicleCategory.PetrolOrDiesel, 0);

        var result = Evaluate(request);

        result.Principal.Should().Be(2_065_500m);
        result.MonthlyPayment.Should().Be(36_196.24m);
    }

    [Fact]
    public void EvaluateLoanRequest_KeepsRegistrationFeeOutsideFeeDiscounts_WhenGreenFeeRaisedToMinimum()
    {
        var request = new LoanRequest(
            2_000_000m, 1_000_000m, 84, RequestedCarCondition.New, RequestedVehicleCategory.ElectricOrHydrogen, 0);

        var result = Evaluate(request);

        result.OriginationFee.Should().Be(new Domain.Fees.OriginationFee(18_000m, 14_000m, 1.60m, true));
        result.RegistrationFee.Should().Be(1_500m);
        result.Principal.Should().Be(1_019_500m);
    }

    [Fact]
    public void EvaluateLoanRequest_PassesMaximumLoanAmountRule_WhenOnlyFeesTakePrincipalAboveThirtyMillion()
    {
        var request = new LoanRequest(
            40_000_000m, 10_000_000m, 60, RequestedCarCondition.New, RequestedVehicleCategory.PetrolOrDiesel, 0);

        var result = Evaluate(request);

        result.ValidationResults.Should().OnlyContain(rule => rule.IsValid);
        result.Principal.Should().Be(30_901_500m);
    }

    [Fact]
    public void EvaluateLoanRequest_FailsMinimumLoanAmountRule_WhenOnlyFeesTakePrincipalAboveMinimum()
    {
        var request = new LoanRequest(
            1_000_000m, 251_000m, 60, RequestedCarCondition.New, RequestedVehicleCategory.PetrolOrDiesel, 0);

        var result = Evaluate(request);

        result.FailedCodes().Should().BeEquivalentTo([LoanRuleCode.MinimumLoanAmount]);
        result.Principal.Should().Be(772_970m);
    }
}
