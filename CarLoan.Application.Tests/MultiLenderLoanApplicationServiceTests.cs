using CarLoan.Application.Requests;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class MultiLenderLoanApplicationServiceTests
{
    private static readonly LoanRequest _defaultRequest =
        new(2_000_000m, 1_000_000m, 84, RequestedCarCondition.New, RequestedVehicleCategory.PetrolOrDiesel, 0);

    private static readonly IReadOnlyDictionary<string, LenderProfile> _profiles = new Dictionary<string, LenderProfile>
    {
        ["LenderA"] = Engines.Lender("LenderA", rules: [new MinimumDownPaymentValidator(150_000m)], generalRate: 10.00m, feeRate: 3.20m),
        ["LenderB"] = Engines.Lender("LenderB", rules: [new MinimumDownPaymentValidator(2_000_000m)])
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
    public void EvaluateLoanRequest_ReturnsEvaluated_WhenEveryLenderDeclinesWellFormedRequest()
    {
        var lenders = Lenders(_service.EvaluateLoanRequest(_defaultRequest with { DownPayment = 0m }));

        lenders.Should().AllSatisfy(lender => lender.IsAccepted.Should().BeFalse());
    }

    [Fact]
    public void EvaluateLoanRequest_UsesGreenInterestRate_WhenVehicleIsElectricOrHydrogen()
    {
        var outcome = _service.EvaluateLoanRequest(_defaultRequest with { VehicleCategory = RequestedVehicleCategory.ElectricOrHydrogen });

        outcome.Lender("LenderA").InterestRate.Should().Be(9.30m);
    }

    [Fact]
    public void EvaluateLoanRequest_AddsOriginationFeeOnTopOfLoan_WhenCalculatingMonthlyPayment()
    {
        _service.EvaluateLoanRequest(_defaultRequest).Lender("LenderA").MonthlyPayment.Should().Be(17_132.42m);
    }

    [Fact]
    public void EvaluateLoanRequest_AddsRegistrationFeeToPrincipal_WhenLenderChargesOne()
    {
        var lender = Lenders(_registrationFeeService.EvaluateLoanRequest(_defaultRequest)).Single();

        lender.RegistrationFee.Should().Be(2_500m);
        lender.Principal.Should().Be(1_034_500m);
        lender.MonthlyPayment.Should().Be(17_173.92m);
    }

    [Fact]
    public void EvaluateLoanRequest_AddsPaymentFeeToMonthlyPayment_WhenLenderChargesOne()
    {
        var lender = Lenders(_paymentFeeService.EvaluateLoanRequest(_defaultRequest)).Single();

        lender.PaymentFee.Should().Be(300m);
        lender.MonthlyPayment.Should().Be(17_432.42m);
    }

    [Fact]
    public void EvaluateLoanRequest_LeavesPaymentFeeOutOfTotalInterest_WhenLenderChargesOne()
    {
        Lenders(_paymentFeeService.EvaluateLoanRequest(_defaultRequest)).Single().TotalInterest.Should().Be(407_123.28m);
    }

    [Fact]
    public void CalculateLoanFigures_ReportsLoanFigures_WhenAmountsAreWellFormed()
    {
        _service.CalculateLoanFigures(5_000_000m, 1_000_000m).Should().Be(new LoanFigures(4_000_000m, 80m, 20m));
    }

    [Theory]
    [InlineData(998_500)]
    [InlineData(999_990)]
    [InlineData(1_000_000)]
    [InlineData(1_002_000)]
    public void CalculateLoanFigures_MatchesEvaluatedLoanFigures_WhenRequestIsWellFormed(decimal downPayment)
    {
        var request = _defaultRequest with { PurchasePrice = 5_000_000m, DownPayment = downPayment };

        _service.CalculateLoanFigures(request.PurchasePrice, request.DownPayment)
            .Should().Be(_service.EvaluateLoanRequest(request).Evaluated().Loan);
    }
}
