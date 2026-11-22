using CarLoan.Application.Requests;
using CarLoan.Domain.Calculators;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class MultiLenderLoanApplicationServiceTests
{
    private static readonly LoanRequest _defaultRequest =
        new(2_000_000m, 1_000_000m, 84, RequestedCarCondition.New, RequestedVehicleCategory.PetrolOrDiesel, 0);

    private static LoanInterestRateProvider RateProvider(decimal generalRate) =>
        new(new RateTable([new RateTier(90m, generalRate)]),
            new RateTable([new RateTier(90m, generalRate - 0.70m)]));

    private static OriginationFeeCalculator FeeCalculator(decimal feeRate) =>
        new(new OriginationFeeSettings([new FeeTier(84, feeRate)], 18_000m, 50m, 1.00m, 6));

    private static readonly IReadOnlyDictionary<string, LenderProfile> _profiles = new Dictionary<string, LenderProfile>
    {
        ["LenderA"] = new LenderProfile(
            "LenderA",
            [new MinimumDownPaymentValidator(150_000m)],
            RateProvider(10.00m),
            FeeCalculator(3.20m),
            0m,
            0m),
        ["LenderB"] = new LenderProfile(
            "LenderB",
            [new MinimumDownPaymentValidator(2_000_000m)],
            RateProvider(8.00m),
            FeeCalculator(2.00m),
            0m,
            0m)
    };

    private readonly MultiLenderLoanApplicationService _service = new(new LoanCalculator(), _profiles);

    private static IReadOnlyList<LenderLoanEvaluationResult> Lenders(LoanEvaluationOutcome outcome) =>
        outcome.Should().BeOfType<LoanEvaluationOutcome.Evaluated>().Subject.Lenders;

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenLoanCalculatorIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new MultiLenderLoanApplicationService(null!, _profiles));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenLenderProfilesIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new MultiLenderLoanApplicationService(new LoanCalculator(), null!));
    }

    [Fact]
    public void Constructor_ThrowsArgumentException_WhenLenderProfilesContainsNullProfile()
    {
        var profiles = new Dictionary<string, LenderProfile> { ["LenderA"] = null! };

        Assert.Throws<ArgumentException>(() => new MultiLenderLoanApplicationService(new LoanCalculator(), profiles));
    }

    [Fact]
    public void Constructor_ThrowsArgumentException_WhenOnlySomeLenderProfilesAreNull()
    {
        var profiles = new Dictionary<string, LenderProfile>(_profiles) { ["LenderC"] = null! };

        Assert.Throws<ArgumentException>(() => new MultiLenderLoanApplicationService(new LoanCalculator(), profiles));
    }

    [Fact]
    public void EvaluateLoanRequest_UsesProfilesCapturedAtConstruction_WhenCallerMutatesProfilesAfterwards()
    {
        var mutableProfiles = new Dictionary<string, LenderProfile>(_profiles);
        var service = new MultiLenderLoanApplicationService(new LoanCalculator(), mutableProfiles);

        mutableProfiles["LenderC"] = null!;

        var results = Lenders(service.EvaluateLoanRequest(_defaultRequest));

        results.Select(result => result.LenderName).Should().BeEquivalentTo(_profiles.Keys);
    }

    [Fact]
    public void EvaluateLoanRequest_ThrowsArgumentNullException_WhenRequestIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _service.EvaluateLoanRequest(null!));
    }

    [Fact]
    public void EvaluateLoanRequest_ReturnsInvalidRequestWithInputErrors_WhenRequestIsMalformed()
    {
        var request = _defaultRequest with { PurchasePrice = 0m, CarAgeInYears = -1 };

        var outcome = _service.EvaluateLoanRequest(request);

        outcome.Should().BeEquivalentTo(new LoanEvaluationOutcome.InvalidRequest(
        [
            new InputError(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive),
            new InputError(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative)
        ]));
    }

    [Fact]
    public void EvaluateLoanRequest_ReturnsEvaluated_WhenEveryLenderDeclinesWellFormedRequest()
    {
        var request = _defaultRequest with { DownPayment = 0m };

        var lenders = Lenders(_service.EvaluateLoanRequest(request));

        Assert.All(lenders, lender => Assert.Contains(lender.ValidationResults, ruleResult => !ruleResult.IsValid));
    }

    [Fact]
    public void EvaluateLoanRequest_LabelsEachResultWithLenderName_WhenMultipleLendersProvided()
    {
        var results = Lenders(_service.EvaluateLoanRequest(_defaultRequest));

        results.Select(result => result.LenderName).Should().BeEquivalentTo(_profiles.Keys);
    }

    [Fact]
    public void EvaluateLoanRequest_ValidatesAgainstEachLendersRules_WhenRulesDiffer()
    {
        var results = Lenders(_service.EvaluateLoanRequest(_defaultRequest));

        var lenderA = results.Single(result => result.LenderName == "LenderA");
        var lenderB = results.Single(result => result.LenderName == "LenderB");

        Assert.All(lenderA.ValidationResults, ruleResult => Assert.True(ruleResult.IsValid));
        Assert.Contains(lenderB.ValidationResults, ruleResult => !ruleResult.IsValid);
    }

    [Fact]
    public void EvaluateLoanRequest_AppliesEachLendersInterestRate_WhenLoanRequestProvided()
    {
        var results = Lenders(_service.EvaluateLoanRequest(_defaultRequest));

        results.Select(result => result.MonthlyPayment).Should().OnlyHaveUniqueItems();
        results.Single(result => result.LenderName == "LenderA").InterestRate.Should().Be(10.00m);
        results.Single(result => result.LenderName == "LenderB").InterestRate.Should().Be(8.00m);
    }

    [Fact]
    public void EvaluateLoanRequest_UsesGreenInterestRate_WhenVehicleIsElectricOrHydrogen()
    {
        var request = _defaultRequest with { VehicleCategory = RequestedVehicleCategory.ElectricOrHydrogen };

        var results = Lenders(_service.EvaluateLoanRequest(request));

        results.Single(result => result.LenderName == "LenderA").InterestRate.Should().Be(9.30m);
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsEachLendersOriginationFee_WhenLoanRequestProvided()
    {
        var results = Lenders(_service.EvaluateLoanRequest(_defaultRequest));

        results.Single(result => result.LenderName == "LenderA").OriginationFee!.Amount.Should().Be(32_000m);
        results.Single(result => result.LenderName == "LenderB").OriginationFee!.Amount.Should().Be(20_000m);
    }

    [Fact]
    public void EvaluateLoanRequest_AddsOriginationFeeOnTopOfLoan_WhenCalculatingMonthlyPayment()
    {
        var withFee = Lenders(_service.EvaluateLoanRequest(_defaultRequest))
            .Single(result => result.LenderName == "LenderA");

        // LenderA finances 1,000,000 plus a 32,000 fee at 10.00% over 84 months.
        var expected = new LoanCalculator().CalculateAnnuityPayment(
            new Domain.Models.LoanTerms(2_000_000m, 1_000_000m, 84, 10.00m, OriginationFee: 32_000m));

        withFee.MonthlyPayment.Should().Be(expected);
    }

    // A lender that charges a registration fee: P2 puts it in the principal with the origination fee.
    private static readonly MultiLenderLoanApplicationService _registrationFeeService = new(
        new LoanCalculator(),
        new Dictionary<string, LenderProfile>
        {
            ["LenderC"] = new LenderProfile("LenderC", [], RateProvider(10.00m), FeeCalculator(3.20m), 2_500m, 0m)
        });

    [Fact]
    public void EvaluateLoanRequest_AddsRegistrationFeeToPrincipal_WhenLenderChargesOne()
    {
        var lender = Lenders(_registrationFeeService.EvaluateLoanRequest(_defaultRequest)).Single();

        // 1,000,000 plus a 32,000 origination fee plus the 2,500 registration fee, at 10.00% over 84 months.
        var expected = new LoanCalculator().CalculateAnnuityPayment(
            new Domain.Models.LoanTerms(2_000_000m, 1_000_000m, 84, 10.00m, OriginationFee: 32_000m, RegistrationFee: 2_500m));

        lender.RegistrationFee.Should().Be(2_500m);
        lender.Principal.Should().Be(1_034_500m);
        lender.MonthlyPayment.Should().Be(expected);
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

    // A lender that charges a payment fee per instalment: P6 adds it to each monthly payment.
    private static readonly MultiLenderLoanApplicationService _paymentFeeService = new(
        new LoanCalculator(),
        new Dictionary<string, LenderProfile>
        {
            ["LenderD"] = new LenderProfile("LenderD", [], RateProvider(10.00m), FeeCalculator(3.20m), 0m, 300m)
        });

    private static readonly Domain.Models.LoanTerms _lenderDTerms =
        new(2_000_000m, 1_000_000m, 84, 10.00m, OriginationFee: 32_000m);

    [Fact]
    public void EvaluateLoanRequest_AddsPaymentFeeToMonthlyPayment_WhenLenderChargesOne()
    {
        var lender = Lenders(_paymentFeeService.EvaluateLoanRequest(_defaultRequest)).Single();

        lender.PaymentFee.Should().Be(300m);
        lender.MonthlyPayment.Should().Be(new LoanCalculator().CalculateAnnuityPayment(_lenderDTerms) + 300m);
    }

    [Fact]
    public void EvaluateLoanRequest_LeavesPaymentFeeOutOfTotalInterest_WhenLenderChargesOne()
    {
        // P5: the payment fee is not interest.
        var lender = Lenders(_paymentFeeService.EvaluateLoanRequest(_defaultRequest)).Single();

        lender.TotalInterest.Should().Be(new LoanCalculator().CalculateTotalInterest(_lenderDTerms));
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
        var results = Lenders(_service.EvaluateLoanRequest(_defaultRequest));

        results.Single(result => result.LenderName == "LenderA").IsAccepted.Should().BeTrue();
        results.Single(result => result.LenderName == "LenderB").IsAccepted.Should().BeFalse();
    }

    [Fact]
    public void EvaluateLoanRequest_ReportsNoLongestTerm_WhenNoLenderRuleLimitsTheTerm()
    {
        var results = Lenders(_service.EvaluateLoanRequest(_defaultRequest));

        results.Should().AllSatisfy(result => result.MaximumLoanPeriodInMonths.Should().BeNull());
    }

    [Fact]
    public void CalculateLoanFigures_ReportsLoanFigures_WhenAmountsAreWellFormed()
    {
        // The stories' reference example: 4,000,000 of 5,000,000 is 80.0%, leaving 20.0% as down payment.
        _service.CalculateLoanFigures(5_000_000m, 1_000_000m)
            .Should().Be(new LoanFigures(4_000_000m, 80.0m, 20.0m));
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
        // The same amounts in a request give a PurchasePrice or DownPayment input error, and a down
        // payment above the price has no share of it to show (docs/api-contract.md). Paying the whole
        // price lifts only the down payment's error, never the price's own.
        _service.CalculateLoanFigures(purchasePrice, downPayment).Should().BeNull();
    }

    [Fact]
    public void CalculateLoanFigures_ReportsWholePricePaidDown_WhenDownPaymentEqualsPurchasePrice()
    {
        // A request needs something left to finance, but the figures exist: nothing financed, 100.0% down.
        _service.CalculateLoanFigures(2_000_000m, 2_000_000m)
            .Should().Be(new LoanFigures(0m, 0.0m, 100.0m));
    }

    [Theory]
    [InlineData(0.01, 0, 0.01, 100.0, 0.0)]
    [InlineData(1_000_000_000_000, 0, 1_000_000_000_000, 100.0, 0.0)]
    [InlineData(2_000_000, 1_999_999.99, 0.01, 0.1, 99.9)]
    public void CalculateLoanFigures_ReportsLoanFigures_WhenAmountsAreAtTheirLimits(
        decimal purchasePrice, decimal downPayment,
        decimal expectedLoanAmount, decimal expectedRatio, decimal expectedDownPaymentPercentage)
    {
        // The smallest and largest well-formed price, and a down payment just short of the price,
        // whose 0.0000005% ratio rounds up to 0.1% (stories, Language 4–5).
        _service.CalculateLoanFigures(purchasePrice, downPayment)
            .Should().Be(new LoanFigures(expectedLoanAmount, expectedRatio, expectedDownPaymentPercentage));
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
        var evaluated = _service.EvaluateLoanRequest(request).Should().BeOfType<LoanEvaluationOutcome.Evaluated>().Subject;

        _service.CalculateLoanFigures(request.PurchasePrice, request.DownPayment).Should().Be(evaluated.Loan);
    }
}
