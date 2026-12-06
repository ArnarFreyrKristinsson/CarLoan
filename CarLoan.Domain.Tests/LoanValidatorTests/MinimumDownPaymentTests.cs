using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Domain.Tests.LoanValidatorTests;

public class MinimumDownPaymentTests
{
    private readonly MinimumDownPaymentValidator _validator = new(150_000m);

    [Fact]
    public void Evaluate_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Evaluate(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-150_000)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenMinimumDownPaymentIsZeroOrNegative(decimal minimumDownPayment)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MinimumDownPaymentValidator(minimumDownPayment));
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenDownPaymentBelowMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(downPayment: 100_000m));

        Assert.False(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumDownPayment, result.Code);
    }

    [Fact]
    public void Evaluate_IsValid_WhenDownPaymentAboveMinimum()
    {
        var result = _validator.Evaluate(Loans.Create());

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumDownPayment, result.Code);
    }

    [Fact]
    public void Evaluate_IsValid_WhenDownPaymentEqualsMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(downPayment: 150_000m));

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumDownPayment, result.Code);
    }

    [Fact]
    public void Evaluate_ReturnsParametersWithMinimum_WhenDownPaymentBelowMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(downPayment: 100_000m));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 150_000m
        });
    }

    [Fact]
    public void Evaluate_ReturnsNullParameters_WhenDownPaymentIsValid()
    {
        var result = _validator.Evaluate(Loans.Create());

        Assert.Null(result.Parameters);
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenDownPaymentBelowConfiguredMinimum()
    {
        var result = new MinimumDownPaymentValidator(300_000m).Evaluate(Loans.Create(downPayment: 200_000m));

        Assert.False(result.IsValid);
        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 300_000m
        });
    }

    [Theory]
    [InlineData(0, 150_000)]
    [InlineData(100_000, 150_000)]
    [InlineData(300_000, 300_000)]
    public void Narrow_KeepsTheHigherMinimumDownPayment_WhenBoundsAlreadyHaveOne(decimal existing, decimal expected)
    {
        _validator.Narrow(LenderBounds.None with { MinimumDownPayment = existing })
            .Should().Be(LenderBounds.None with { MinimumDownPayment = expected });
    }

    [Fact]
    public void Narrow_ThrowsArgumentNullException_WhenBoundsIsNull()
    {
        // api-contract.md: a null input is a programming error and throws; like Evaluate,
        // Narrow rejects it up front as ArgumentNullException naming the parameter.
        var act = () => _validator.Narrow(null!);

        act.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("bounds");
    }
}
