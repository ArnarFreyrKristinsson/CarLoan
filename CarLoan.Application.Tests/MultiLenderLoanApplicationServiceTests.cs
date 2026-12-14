using CarLoan.Application.Requests;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class MultiLenderLoanApplicationServiceTests
{
    private static readonly LoanRequest _defaultRequest =
        new(2_000_000m, 1_000_000m, 84, RequestedCarCondition.New, RequestedVehicleCategory.PetrolOrDiesel, 0);

    // LenderB asks for 2,000,000 down, so it declines the default request that LenderA accepts.
    private static readonly IReadOnlyDictionary<string, LenderProfile> _profiles = new Dictionary<string, LenderProfile>
    {
        ["LenderA"] = Engines.Lender("LenderA", rules: [new MinimumDownPaymentValidator(150_000m)], generalRate: 10.00m, feeRate: 3.20m),
        ["LenderB"] = Engines.Lender("LenderB", rules: [new MinimumDownPaymentValidator(2_000_000m)], generalRate: 8.00m, feeRate: 2.00m)
    };

    private static readonly MultiLenderLoanApplicationService _registrationFeeService =
        Engines.With(Engines.Lender("LenderC", registrationFee: 2_500m));

    private static readonly MultiLenderLoanApplicationService _paymentFeeService =
        Engines.With(Engines.Lender("LenderD", paymentFee: 300m));

    private readonly MultiLenderLoanApplicationService _service = Engines.With(_profiles);

    private static IReadOnlyList<LenderLoanEvaluationResult> Lenders(LoanEvaluationOutcome outcome) => outcome.Evaluated().Lenders;

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenLoanPricerIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new MultiLenderLoanApplicationService(null!, _profiles));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenLenderProfilesIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new MultiLenderLoanApplicationService(Engines.Pricer, null!));
    }

    [Fact]
    public void Constructor_ThrowsArgumentException_WhenLenderProfilesContainsNullProfile()
    {
        var profiles = new Dictionary<string, LenderProfile> { ["LenderA"] = null! };

        Assert.Throws<ArgumentException>(() => new MultiLenderLoanApplicationService(Engines.Pricer, profiles));
    }

    [Fact]
    public void Constructor_ThrowsArgumentException_WhenOnlySomeLenderProfilesAreNull()
    {
        var profiles = new Dictionary<string, LenderProfile>(_profiles) { ["LenderC"] = null! };

        Assert.Throws<ArgumentException>(() => new MultiLenderLoanApplicationService(Engines.Pricer, profiles));
    }

    [Fact]
    public void EvaluateLoanRequest_UsesProfilesCapturedAtConstruction_WhenCallerMutatesProfilesAfterwards()
    {
        var mutableProfiles = new Dictionary<string, LenderProfile>(_profiles);
        var service = new MultiLenderLoanApplicationService(Engines.Pricer, mutableProfiles);

        mutableProfiles["LenderC"] = null!;

        Lenders(service.EvaluateLoanRequest(_defaultRequest)).Select(result => result.LenderName).Should().BeEquivalentTo(_profiles.Keys);
    }

    [Fact]
    public void EvaluateLoanRequest_ThrowsArgumentNullException_WhenRequestIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _service.EvaluateLoanRequest(null!));
    }

    [Fact]
    public void EvaluateLoanRequest_ReturnsInvalidRequestWithInputErrors_WhenRequestIsMalformed()
    {
        var outcome = _service.EvaluateLoanRequest(_defaultRequest with { PurchasePrice = 0m, CarCondition = RequestedCarCondition.Used, CarAgeInYears = -1 });

        outcome.Should().BeEquivalentTo(new LoanEvaluationOutcome.InvalidRequest(
        [
            new InputError(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive),
            new InputError(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative)
        ]));
    }

    [Fact]
    public void EvaluateLoanRequest_ReturnsEvaluated_WhenNewCarHasNegativeAge()
    {
        // Owner decision: a new car's age is never checked.
        _service.EvaluateLoanRequest(_defaultRequest with { CarAgeInYears = -1 })
            .Should().BeOfType<LoanEvaluationOutcome.Evaluated>();
    }

    [Fact]
    public void EvaluateLoanRequest_ReturnsEvaluated_WhenNewCarHasNoAge()
    {
        _service.EvaluateLoanRequest(_defaultRequest with { CarAgeInYears = null })
            .Should().BeOfType<LoanEvaluationOutcome.Evaluated>();
    }

    [Fact]
    public void EvaluateLoanRequest_ReturnsEvaluated_WhenEveryLenderDeclinesWellFormedRequest()
    {
        var lenders = Lenders(_service.EvaluateLoanRequest(_defaultRequest with { DownPayment = 0m }));

        lenders.Should().AllSatisfy(lender => lender.IsAccepted.Should().BeFalse());
    }

    [Fact]
    public void EvaluateLoanRequest_LabelsEachResultWithLenderName_WhenMultipleLendersProvided()
    {
        Lenders(_service.EvaluateLoanRequest(_defaultRequest)).Select(result => result.LenderName).Should().BeEquivalentTo(_profiles.Keys);
    }

    [Fact]
    public void EvaluateLoanRequest_ValidatesAgainstEachLendersRules_WhenRulesDiffer()
    {
        var outcome = _service.EvaluateLoanRequest(_defaultRequest);

        outcome.Lender("LenderA").FailedCodes().Should().BeEmpty();
        outcome.Lender("LenderB").FailedCodes().Should().Equal(Domain.Models.LoanRuleCode.MinimumDownPayment);
    }

    [Fact]
    public void EvaluateLoanRequest_AppliesEachLendersInterestRate_WhenLoanRequestProvided()
    {
        var outcome = _service.EvaluateLoanRequest(_defaultRequest);

        Lenders(outcome).Select(result => result.MonthlyPayment).Should().OnlyHaveUniqueItems();
        outcome.Lender("LenderA").InterestRate.Should().Be(10.00m);
        outcome.Lender("LenderB").InterestRate.Should().Be(8.00m);
    }

    [Fact]
    public void EvaluateLoanRequest_UsesGreenInterestRate_WhenVehicleIsElectricOrHydrogen()
    {
        var outcome = _service.EvaluateLoanRequest(_defaultRequest with { VehicleCategory = RequestedVehicleCategory.ElectricOrHydrogen });

        outcome.Lender("LenderA").InterestRate.Should().Be(9.30m);
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsEachLendersOriginationFee_WhenLoanRequestProvided()
    {
        // 3.20% and 2.00% of the 1,000,000 loan.
        var outcome = _service.EvaluateLoanRequest(_defaultRequest);

        outcome.Lender("LenderA").OriginationFee!.Amount.Should().Be(32_000m);
        outcome.Lender("LenderB").OriginationFee!.Amount.Should().Be(20_000m);
    }

    [Fact]
    public void EvaluateLoanRequest_AddsOriginationFeeOnTopOfLoan_WhenCalculatingMonthlyPayment()
    {
        // P2 and §7: 1,000,000 + 32,000 = 1,032,000 at 10.00% (r = 0.10 ÷ 12) over 84 months is 17,132.42.
        _service.EvaluateLoanRequest(_defaultRequest).Lender("LenderA").MonthlyPayment.Should().Be(17_132.42m);
    }

    [Fact]
    public void EvaluateLoanRequest_AddsRegistrationFeeToPrincipal_WhenLenderChargesOne()
    {
        // P2 and §7: 1,000,000 + 32,000 + 2,500 = 1,034,500 at 10.00% over 84 months is 17,173.92.
        var lender = Lenders(_registrationFeeService.EvaluateLoanRequest(_defaultRequest)).Single();

        lender.RegistrationFee.Should().Be(2_500m);
        lender.Principal.Should().Be(1_034_500m);
        lender.MonthlyPayment.Should().Be(17_173.92m);
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsRegistrationFee_WhenTermHasNoOriginationFee()
    {
        // The fee schedule ends at 84 months; the registration fee does not depend on the term.
        var lender = Lenders(_registrationFeeService.EvaluateLoanRequest(_defaultRequest with { LoanPeriodInMonths = 85 })).Single();

        lender.OriginationFee.Should().BeNull();
        lender.Principal.Should().BeNull();
        lender.RegistrationFee.Should().Be(2_500m);
    }

    [Fact]
    public void EvaluateLoanRequest_AddsPaymentFeeToMonthlyPayment_WhenLenderChargesOne()
    {
        // P6: the 17,132.42 annuity on 1,032,000 plus 300.
        var lender = Lenders(_paymentFeeService.EvaluateLoanRequest(_defaultRequest)).Single();

        lender.PaymentFee.Should().Be(300m);
        lender.MonthlyPayment.Should().Be(17_432.42m);
    }

    [Fact]
    public void EvaluateLoanRequest_LeavesPaymentFeeOutOfTotalInterest_WhenLenderChargesOne()
    {
        // P5: 17,132.42 × 84 − 1,032,000 = 407,123.28; the payment fee is not interest.
        Lenders(_paymentFeeService.EvaluateLoanRequest(_defaultRequest)).Single().TotalInterest.Should().Be(407_123.28m);
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsPaymentFee_WhenThereIsNoPayment()
    {
        var lender = Lenders(_paymentFeeService.EvaluateLoanRequest(_defaultRequest with { LoanPeriodInMonths = 85 })).Single();

        lender.MonthlyPayment.Should().BeNull();
        lender.PaymentFee.Should().Be(300m);
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsWhetherEachLenderAccepts_WhenRulesDiffer()
    {
        var outcome = _service.EvaluateLoanRequest(_defaultRequest);

        outcome.Lender("LenderA").IsAccepted.Should().BeTrue();
        outcome.Lender("LenderB").IsAccepted.Should().BeFalse();
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsNoLongestTerm_WhenNoLenderRuleLimitsTheTerm()
    {
        Lenders(_service.EvaluateLoanRequest(_defaultRequest)).Should().AllSatisfy(result => result.MaximumLoanPeriodInMonths.Should().BeNull());
    }

    [Fact]
    public void CalculateLoanFigures_ReportsLoanFigures_WhenAmountsAreWellFormed()
    {
        // The stories' reference example: 4,000,000 of 5,000,000 is 80%, leaving 20% as down payment.
        _service.CalculateLoanFigures(5_000_000m, 1_000_000m).Should().Be(new LoanFigures(4_000_000m, 80m, 20m));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    [InlineData(1_000_000_000_000.01, 0)]
    [InlineData(2_000_000, -1)]
    [InlineData(2_000_000, 2_000_000.01)]
    [InlineData(2_000_000, 3_000_000)]
    [InlineData(1_000_000_000_000.01, 1_000_000_000_000.01)]
    public void CalculateLoanFigures_ReturnsNull_WhenAnAmountIsOutOfBoundsOrDownPaymentExceedsPrice(decimal purchasePrice, decimal downPayment)
    {
        // docs/api-contract.md: defined for a price that is not a PurchasePrice input error and a down
        // payment from 0 up to and including the price.
        _service.CalculateLoanFigures(purchasePrice, downPayment).Should().BeNull();
    }

    [Fact]
    public void CalculateLoanFigures_ReportsExactUnroundedShares_WhenRatioDoesNotTerminate()
    {
        // docs/api-contract.md: FinancingRatio is the loan amount over the price as a percent, exact;
        // DownPaymentShare is 100 − FinancingRatio.
        // (3,000,000 − 1,000,000) / 3,000,000 = 0.6666666666666666666666666667 (decimal's last digit
        // rounds), × 100 = 66.66666666666666666666666667; 100 − that = 33.33333333333333333333333333.
        _service.CalculateLoanFigures(3_000_000m, 1_000_000m)
            .Should().Be(new LoanFigures(2_000_000m, 66.66666666666666666666666667m, 33.33333333333333333333333333m));
    }

    [Fact]
    public void CalculateLoanFigures_ReportsWholePricePaidDown_WhenDownPaymentEqualsPurchasePrice()
    {
        // A request needs something left to finance, but the figures exist: nothing financed, 100% down.
        _service.CalculateLoanFigures(2_000_000m, 2_000_000m).Should().Be(new LoanFigures(0m, 0m, 100m));
    }

    [Theory]
    [InlineData(0.01, 0, 0.01, 100, 0)]
    [InlineData(1_000_000_000_000, 0, 1_000_000_000_000, 100, 0)]
    [InlineData(2_000_000, 1_999_999.99, 0.01, 0.0000005, 99.9999995)]
    public void CalculateLoanFigures_ReportsLoanFigures_WhenAmountsAreAtTheirLimits(
        decimal purchasePrice, decimal downPayment,
        decimal expectedLoanAmount, decimal expectedRatio, decimal expectedDownPaymentShare)
    {
        // The smallest and largest well-formed price, and a down payment just short of the price:
        // 0.01 of 2,000,000 is 0.0000005%, exact, not rounded for display.
        _service.CalculateLoanFigures(purchasePrice, downPayment)
            .Should().Be(new LoanFigures(expectedLoanAmount, expectedRatio, expectedDownPaymentShare));
    }

    [Theory]
    [InlineData(998_500)]
    [InlineData(999_990)]
    [InlineData(1_000_000)]
    [InlineData(1_002_000)]
    public void CalculateLoanFigures_MatchesEvaluatedLoanFigures_WhenRequestIsWellFormed(decimal downPayment)
    {
        // One set of figures per price and down payment, whichever call reports them.
        var request = _defaultRequest with { PurchasePrice = 5_000_000m, DownPayment = downPayment };

        _service.CalculateLoanFigures(request.PurchasePrice, request.DownPayment)
            .Should().Be(_service.EvaluateLoanRequest(request).Evaluated().Loan);
    }
}
