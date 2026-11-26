using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;
using Xunit;

namespace CarLoan.Domain.Tests.LoanValidatorTests;

public class MinimumDownPaymentTests
{
    private readonly LoanTerms _defaultLoanTerms = new(2000000m, 1000000m, 84, 10.35m);
    private readonly Car _defaultCar = new(CarCondition.New, VehicleCategory.PetrolOrDiesel, 0);
    private readonly MinimumDownPaymentValidator _validator = new(150000m);

    [Fact]
    public void Evaluate_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Evaluate(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-150000)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenMinimumDownPaymentIsZeroOrNegative(decimal configuredMinimumDownPayment)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MinimumDownPaymentValidator(configuredMinimumDownPayment));
    }

    [Fact]
    public void MinimumDownPayment_IsTheConfiguredMinimum_WhenRuleIsCreated()
    {
        IDownPaymentMinimum rule = new MinimumDownPaymentValidator(150_000m);

        rule.MinimumDownPayment.Should().Be(150_000m);
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenDownPaymentLessThan150k()
    {
        var loanTerms = _defaultLoanTerms with { DownPayment = 100000m };
        var loan = new Loan(loanTerms, _defaultCar);

        var result = _validator.Evaluate(loan);

        Assert.False(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumDownPayment, result.Code);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
    }

    [Fact]
    public void Evaluate_IsValid_WhenDownPaymentMoreThan150k()
    {
        var loan = new Loan(_defaultLoanTerms, _defaultCar);

        var result = _validator.Evaluate(loan);

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumDownPayment, result.Code);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Evaluate_IsValid_WhenDownPaymentExactly150k()
    {
        var loanTerms = _defaultLoanTerms with { DownPayment = 150000m };
        var loan = new Loan(loanTerms, _defaultCar);

        var result = _validator.Evaluate(loan);

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumDownPayment, result.Code);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Evaluate_ReturnsParametersWithMinimum_WhenDownPaymentLessThan150k()
    {
        var loanTerms = _defaultLoanTerms with { DownPayment = 100000m };
        var loan = new Loan(loanTerms, _defaultCar);

        var result = _validator.Evaluate(loan);

        Assert.NotNull(result.Parameters);
        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 150000m
        });
    }

    [Fact]
    public void Evaluate_ReturnsNullParameters_WhenDownPaymentIsValid()
    {
        var loan = new Loan(_defaultLoanTerms, _defaultCar);

        var result = _validator.Evaluate(loan);

        Assert.Null(result.Parameters);
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenDownPaymentBelowConfiguredMinimum()
    {
        var validator = new MinimumDownPaymentValidator(300000m);
        var loanTerms = _defaultLoanTerms with { DownPayment = 200000m };
        var loan = new Loan(loanTerms, _defaultCar);

        var result = validator.Evaluate(loan);

        Assert.False(result.IsValid);
        Assert.NotNull(result.Parameters);
        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 300000m
        });
    }
}
