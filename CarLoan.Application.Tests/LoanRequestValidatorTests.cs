using CarLoan.Application.Mapping;
using CarLoan.Application.Requests;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LoanRequestValidatorTests
{
    [Fact]
    public void Validate_ThrowsArgumentNullException_WhenRequestIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => LoanRequestValidator.Validate(null!));
    }

    [Theory]
    [InlineData(500_000, RequestedCarCondition.New, 0)]
    // At the edges: down payment not negative, below the price, used car age not negative.
    [InlineData(0, RequestedCarCondition.New, 0)]
    [InlineData(1_999_999.99, RequestedCarCondition.New, 0)]
    [InlineData(500_000, RequestedCarCondition.Used, 0)]
    // Owner decision: a new car's age is never checked, so no age it sends is an input error.
    [InlineData(500_000, RequestedCarCondition.New, -1)]
    [InlineData(500_000, RequestedCarCondition.New, int.MinValue)]
    [InlineData(500_000, RequestedCarCondition.New, null)]
    public void Validate_ReturnsNoErrors_WhenRequestIsWellFormed(decimal downPayment, RequestedCarCondition carCondition, int? carAgeInYears)
    {
        var request = Requests.Create(purchasePrice: 2_000_000m, downPayment: downPayment, carCondition: carCondition, carAgeInYears: carAgeInYears);

        LoanRequestValidator.Validate(request).Should().BeEmpty();
    }

    [Fact]
    public void Validate_ReturnsNoErrors_WhenPositiveFieldsAreAtTheirSmallestValue()
    {
        var request = Requests.Create(purchasePrice: 0.01m, downPayment: 0m, loanPeriodInMonths: 1);

        LoanRequestValidator.Validate(request).Should().BeEmpty();
    }

    public static TheoryData<LoanRequest> RequestsTheMapperRejects => new()
    {
        Requests.Create(carCondition: Requests.UnsupportedCarCondition),
        Requests.Create(vehicleCategory: Requests.UnsupportedVehicleCategory),
        Requests.Create(carCondition: RequestedCarCondition.Used, carAgeInYears: -1),
        Requests.Create(carCondition: RequestedCarCondition.Used, carAgeInYears: null)
    };

    [Theory]
    [MemberData(nameof(RequestsTheMapperRejects))]
    public void Validate_ReportsAnError_WhenMapperWouldRejectRequest(LoanRequest request)
    {
        Assert.ThrowsAny<ArgumentException>(() => LoanRequestMapper.ToLoan(request));

        LoanRequestValidator.Validate(request).Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ReportsPurchasePriceMustBePositive_WhenPurchasePriceIsZeroOrNegative(decimal purchasePrice)
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(purchasePrice: purchasePrice));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive)]);
    }

    [Fact]
    public void Validate_ReportsDownPaymentMustNotBeNegative_WhenDownPaymentIsNegative()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(downPayment: -1m));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.DownPayment), InputErrorKind.MustNotBeNegative)]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_ReportsLoanPeriodMustBePositive_WhenLoanPeriodIsZeroOrNegative(int loanPeriodInMonths)
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(loanPeriodInMonths: loanPeriodInMonths));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.MustBePositive)]);
    }

    [Fact]
    public void Validate_ReportsCarConditionUnsupported_WhenCarConditionIsUndefined()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(carCondition: Requests.UnsupportedCarCondition));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.CarCondition), InputErrorKind.Unsupported)]);
    }

    [Fact]
    public void Validate_ReportsVehicleCategoryUnsupported_WhenVehicleCategoryIsUndefined()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(vehicleCategory: Requests.UnsupportedVehicleCategory));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.VehicleCategory), InputErrorKind.Unsupported)]);
    }

    [Fact]
    public void Validate_ReportsCarAgeMustNotBeNegative_WhenUsedCarHasNegativeAge()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(carCondition: RequestedCarCondition.Used, carAgeInYears: -1));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative)]);
    }

    [Fact]
    public void Validate_ReportsCarAgeRequired_WhenUsedCarHasNoAge()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(carCondition: RequestedCarCondition.Used, carAgeInYears: null));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.CarAgeInYears), InputErrorKind.Required)]);
    }

    [Fact]
    public void Validate_ReportsOnlyCarConditionUnsupported_WhenUnsupportedCarConditionHasNoAge()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(carCondition: Requests.UnsupportedCarCondition, carAgeInYears: null));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.CarCondition), InputErrorKind.Unsupported)]);
    }

    [Fact]
    public void Validate_ReturnsNoErrors_WhenFieldsAreAtTheirLargestValue()
    {
        var request = Requests.Create(purchasePrice: 1_000_000_000_000m, loanPeriodInMonths: 1_200);

        LoanRequestValidator.Validate(request).Should().BeEmpty();
    }

    [Fact]
    public void Validate_ReportsPurchasePriceTooLarge_WhenPurchasePriceIsAboveMaximum()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(purchasePrice: 1_000_000_000_000.01m));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.PurchasePrice), InputErrorKind.TooLarge)]);
    }

    [Fact]
    public void Validate_ReportsLoanPeriodTooLarge_WhenLoanPeriodIsAboveMaximum()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(loanPeriodInMonths: 1_201));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.TooLarge)]);
    }

    [Theory]
    [InlineData(2_000_000)]
    [InlineData(3_000_000)]
    public void Validate_ReportsDownPaymentMustBeLessThanPurchasePrice_WhenNothingIsLeftToFinance(decimal downPayment)
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(purchasePrice: 2_000_000m, downPayment: downPayment));

        errors.Should().BeEquivalentTo(
            [new InputError(nameof(LoanRequest.DownPayment), InputErrorKind.MustBeLessThanPurchasePrice)]);
    }

    [Fact]
    public void Validate_ReportsOnlyPurchasePrice_WhenPurchasePriceIsNotPositiveAndDownPaymentIsZero()
    {
        var errors = LoanRequestValidator.Validate(Requests.Create(purchasePrice: 0m, downPayment: 0m));

        errors.Should().BeEquivalentTo([new InputError(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive)]);
    }

    [Fact]
    public void Validate_ReportsEveryMalformedField_WhenSeveralFieldsAreMalformed()
    {
        var request = Requests.Create(purchasePrice: 0m, downPayment: -1m, carCondition: RequestedCarCondition.Used, carAgeInYears: -1);

        var errors = LoanRequestValidator.Validate(request);

        errors.Should().BeEquivalentTo(
        [
            new InputError(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive),
            new InputError(nameof(LoanRequest.DownPayment), InputErrorKind.MustNotBeNegative),
            new InputError(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative)
        ]);
    }
}
