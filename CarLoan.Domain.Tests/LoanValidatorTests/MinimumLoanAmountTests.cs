using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Domain.Tests.LoanValidatorTests;

public class MinimumLoanAmountTests
{
    private readonly MinimumLoanAmountValidator _validator = new(750_000m);

    [Fact]
    public void Evaluate_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Evaluate(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-750_000)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenMinimumLoanAmountIsZeroOrNegative(decimal minimumLoanAmount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MinimumLoanAmountValidator(minimumLoanAmount));
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenLoanAmountBelowMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(purchasePrice: 800_000m, downPayment: 100_000m));

        Assert.False(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumLoanAmount, result.Code);
    }

    [Fact]
    public void Evaluate_IsValid_WhenLoanAmountAboveMinimum()
    {
        var result = _validator.Evaluate(Loans.Create());

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumLoanAmount, result.Code);
    }

    [Fact]
    public void Evaluate_IsValid_WhenLoanAmountEqualsMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(purchasePrice: 900_000m, downPayment: 150_000m));

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumLoanAmount, result.Code);
    }

    [Fact]
    public void Evaluate_ReturnsParametersWithMinimum_WhenLoanAmountBelowMinimum()
    {
        var result = _validator.Evaluate(Loans.Create(purchasePrice: 800_000m, downPayment: 100_000m));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 750_000m
        });
    }

    [Fact]
    public void Evaluate_ReturnsNullParameters_WhenLoanAmountIsValid()
    {
        var result = _validator.Evaluate(Loans.Create());

        Assert.Null(result.Parameters);
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenLoanAmountBelowConfiguredMinimum()
    {
        var result = new MinimumLoanAmountValidator(1_500_000m).Evaluate(Loans.Create());

        Assert.False(result.IsValid);
        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 1_500_000m
        });
    }

    [Fact]
    public void Narrow_SetsItsMinimumLoanAmount_WhenBoundsHaveNone()
    {
        _validator.Narrow(LenderBounds.None).Should().Be(LenderBounds.None with { MinimumLoanAmount = 750_000m });
    }

    [Theory]
    [InlineData(0, 750_000)]
    [InlineData(500_000, 750_000)]
    [InlineData(1_000_000, 1_000_000)]
    public void Narrow_KeepsTheHigherMinimumLoanAmount_WhenBoundsAlreadyHaveOne(decimal existing, decimal expected)
    {
        _validator.Narrow(LenderBounds.None with { MinimumLoanAmount = existing })
            .Should().Be(LenderBounds.None with { MinimumLoanAmount = expected });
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
