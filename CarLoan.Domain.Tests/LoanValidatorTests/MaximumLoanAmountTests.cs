using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Domain.Tests.LoanValidatorTests;

public class MaximumLoanAmountTests
{
    private readonly MaximumLoanAmountValidator _validator = new(30_000_000m);

    [Fact]
    public void Evaluate_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Evaluate(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30_000_000)]
    public void Constructor_ThrowsArgumentOutOfRangeException_WhenMaximumLoanAmountIsZeroOrNegative(decimal maximumLoanAmount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MaximumLoanAmountValidator(maximumLoanAmount));
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenLoanAmountAboveMaximum()
    {
        var result = _validator.Evaluate(Loans.Create(purchasePrice: 40_000_000m, downPayment: 9_000_000m));

        Assert.False(result.IsValid);
        Assert.Equal(LoanRuleCode.MaximumLoanAmount, result.Code);
    }

    [Fact]
    public void Evaluate_IsValid_WhenLoanAmountEqualsMaximum()
    {
        var result = _validator.Evaluate(Loans.Create(purchasePrice: 40_000_000m, downPayment: 10_000_000m));

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MaximumLoanAmount, result.Code);
    }

    [Fact]
    public void Evaluate_IsValid_WhenLoanAmountBelowMaximum()
    {
        var result = _validator.Evaluate(Loans.Create());

        Assert.True(result.IsValid);
        Assert.Null(result.Parameters);
    }

    [Fact]
    public void Evaluate_ReturnsParametersWithMaximum_WhenLoanAmountAboveMaximum()
    {
        var result = _validator.Evaluate(Loans.Create(purchasePrice: 40_000_000m, downPayment: 9_000_000m));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Maximum] = 30_000_000m
        });
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenLoanAmountAboveConfiguredMaximum()
    {
        var result = new MaximumLoanAmountValidator(500_000m).Evaluate(Loans.Create());

        Assert.False(result.IsValid);
        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Maximum] = 500_000m
        });
    }
}
