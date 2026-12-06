using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Domain.Tests.LoanValidatorTests;

public class MinimumLoanPeriodTests
{
    private readonly MinimumLoanPeriodValidator _validator = new(6);

    [Fact]
    public void Evaluate_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Evaluate(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-6)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenMinimumLoanPeriodIsZeroOrNegative(int minimumLoanPeriodMonths)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MinimumLoanPeriodValidator(minimumLoanPeriodMonths));
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenLoanPeriodBelowMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(loanPeriodInMonths: 4));

        Assert.False(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumLoanPeriod, result.Code);
    }

    [Fact]
    public void Evaluate_IsValid_WhenLoanPeriodEqualsMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(loanPeriodInMonths: 6));

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumLoanPeriod, result.Code);
    }

    [Fact]
    public void Evaluate_IsValid_WhenLoanPeriodAboveMinimum()
    {
        var result = _validator.Evaluate(Loans.Create());

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumLoanPeriod, result.Code);
    }

    [Fact]
    public void Evaluate_ReturnsParametersWithMinimum_WhenLoanPeriodBelowMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(loanPeriodInMonths: 4));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 6m
        });
    }

    [Fact]
    public void Evaluate_ReturnsNullParameters_WhenLoanPeriodIsValid()
    {
        var result = _validator.Evaluate(Loans.Create());

        Assert.Null(result.Parameters);
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenLoanPeriodBelowConfiguredMinimum()
    {
        var result = new MinimumLoanPeriodValidator(12).Evaluate(Loans.Create(loanPeriodInMonths: 10));

        Assert.False(result.IsValid);
        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 12m
        });
    }

    [Theory]
    [InlineData(null, 6)]
    [InlineData(3, 6)]
    [InlineData(12, 12)]
    public void Narrow_KeepsTheLongerMinimumLoanPeriod_WhenBoundsAlreadyHaveOne(int? existing, int expected)
    {
        _validator.Narrow(LenderBounds.None with { MinimumLoanPeriodInMonths = existing })
            .Should().Be(LenderBounds.None with { MinimumLoanPeriodInMonths = expected });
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
