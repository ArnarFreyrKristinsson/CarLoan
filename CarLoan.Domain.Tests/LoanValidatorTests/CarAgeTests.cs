using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Domain.Tests.LoanValidatorTests;

public class CarAgeTests
{
    private static readonly CarAgeLimits _defaultLimits = new(80m, 12, 20);
    private static readonly LoanPeriodLimits _defaultPeriodLimits = new(80m, 84, 72);
    private readonly CarAgeValidator _validator = new(_defaultLimits, _defaultPeriodLimits);

    [Fact]
    public void Evaluate_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Evaluate(null!));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenLimitsIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CarAgeValidator(null!, _defaultPeriodLimits));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenPeriodLimitsIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new CarAgeValidator(_defaultLimits, null!));
    }

    [Theory]
    [InlineData(25, 84, 20)]
    [InlineData(90, 84, 12)]
    public void Evaluate_IsValid_WhenCarIsNew(decimal loanRatio, int loanPeriodInMonths, int carAgeInYears)
    {
        var result = _validator.Evaluate(Loans.AtRatio(loanRatio, loanPeriodInMonths, carAgeInYears, CarCondition.New));

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.CarAge, result.Code);
    }

    [Theory]
    [InlineData(85, 84, 5)]
    [InlineData(85, 72, 6)]
    [InlineData(90, 84, 1)]
    [InlineData(80.01, 84, 5)]
    public void Evaluate_IsValid_WhenCombinedYearsWithinHighRatioLimit(decimal loanRatio, int loanPeriodInMonths, int carAgeInYears)
    {
        var result = _validator.Evaluate(Loans.AtRatio(loanRatio, loanPeriodInMonths, carAgeInYears));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(85, 84, 6)]
    [InlineData(90, 72, 7)]
    public void Evaluate_IsNotValid_WhenCombinedYearsExceedHighRatioLimit(decimal loanRatio, int loanPeriodInMonths, int carAgeInYears)
    {
        var result = _validator.Evaluate(Loans.AtRatio(loanRatio, loanPeriodInMonths, carAgeInYears));

        Assert.False(result.IsValid);
        Assert.Equal(LoanRuleCode.CarAge, result.Code);
    }

    [Theory]
    [InlineData(80, 84, 13)]
    [InlineData(50, 84, 13)]
    [InlineData(80, 72, 14)]
    public void Evaluate_IsValid_WhenCombinedYearsWithinStandardLimit(decimal loanRatio, int loanPeriodInMonths, int carAgeInYears)
    {
        var result = _validator.Evaluate(Loans.AtRatio(loanRatio, loanPeriodInMonths, carAgeInYears));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(80, 84, 14)]
    public void Evaluate_IsNotValid_WhenCombinedYearsExceedStandardLimit(decimal loanRatio, int loanPeriodInMonths, int carAgeInYears)
    {
        var result = _validator.Evaluate(Loans.AtRatio(loanRatio, loanPeriodInMonths, carAgeInYears));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Evaluate_UsesFractionalTermYears_WhenLoanPeriodIsNotWholeYears()
    {
        var result = _validator.Evaluate(Loans.AtRatio(85m, 30, 9));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Evaluate_ReturnsHighRatioLimitParameters_WhenHighRatioLimitExceeded()
    {
        var result = _validator.Evaluate(Loans.AtRatio(85m, 84, 6));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumCombinedYears] = 12m,
            [LoanRuleParameter.LoanRatioThreshold] = 80m,
            [LoanRuleParameter.CombinedYears] = 13m,
            [LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold] = 84m,
            [LoanRuleParameter.MaximumCombinedYearsWithinThreshold] = 20m
        });
    }

    [Theory]
    [InlineData(85, 84, 8, 84)]
    [InlineData(80.01, 12, 13, 84)]
    [InlineData(90, 12, 14, 72)]
    [InlineData(85, 12, 19, 12)]
    [InlineData(85, 12, 20, 0)]
    [InlineData(85, 12, 25, 0)]
    public void Evaluate_ReturnsLongestTermWithinThreshold_WhenRatioAboveThreshold(
        decimal loanRatio, int loanPeriodInMonths, int carAgeInYears, int expectedMonths)
    {
        var result = _validator.Evaluate(Loans.AtRatio(loanRatio, loanPeriodInMonths, carAgeInYears));

        Assert.False(result.IsValid);
        result.Parameters![LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold].Should().Be(expectedMonths);
    }

    [Fact]
    public void Evaluate_ReturnsStandardLimitParameters_WhenStandardLimitExceededAtThreshold()
    {
        var result = _validator.Evaluate(Loans.AtRatio(80m, 84, 14));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumCombinedYears] = 20m,
            [LoanRuleParameter.LoanRatioThreshold] = 80m,
            [LoanRuleParameter.CombinedYears] = 21m
        });
    }

    [Fact]
    public void Evaluate_ReturnsNullParameters_WhenCarAgeIsValid()
    {
        var result = _validator.Evaluate(Loans.AtRatio(50m, 84, 5));

        Assert.Null(result.Parameters);
    }

    [Fact]
    public void MaximumLoanPeriodInMonths_ReturnsNull_WhenCarIsNew()
    {
        Assert.Null(_validator.MaximumLoanPeriodInMonths(Loans.AtRatio(85m, 84, 30, CarCondition.New)));
    }

    [Theory]
    [InlineData(85, 8, 48)]
    [InlineData(80, 8, 144)]
    [InlineData(85, 11, 12)]
    public void MaximumLoanPeriodInMonths_ReturnsYearsLeftUnderCapInMonths_WhenUsedCarYoungerThanCap(
        decimal loanRatio, int carAgeInYears, int expectedMonths)
    {
        Assert.Equal(expectedMonths, _validator.MaximumLoanPeriodInMonths(Loans.AtRatio(loanRatio, 60, carAgeInYears)));
    }

    [Theory]
    [InlineData(85, 12)]
    [InlineData(85, 13)]
    [InlineData(80, 20)]
    public void MaximumLoanPeriodInMonths_ReturnsZero_WhenUsedCarAtOrPastCap(decimal loanRatio, int carAgeInYears)
    {
        Assert.Equal(0, _validator.MaximumLoanPeriodInMonths(Loans.AtRatio(loanRatio, 60, carAgeInYears)));
    }

    [Fact]
    public void MaximumLoanPeriodInMonths_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.MaximumLoanPeriodInMonths(null!));
    }

    [Theory]
    [InlineData(85, 0)]
    [InlineData(85, 7)]
    [InlineData(85, 11)]
    [InlineData(80, 0)]
    [InlineData(80, 13)]
    [InlineData(80, 19)]
    public void MaximumLoanPeriodInMonths_ReturnsTermWhereEvaluateStartsFailing_WhenUsedCarYoungerThanCap(decimal loanRatio, int carAgeInYears)
    {
        int longest = _validator.MaximumLoanPeriodInMonths(Loans.AtRatio(loanRatio, 12, carAgeInYears))!.Value;

        _validator.Evaluate(Loans.AtRatio(loanRatio, longest, carAgeInYears)).IsValid.Should().BeTrue();
        _validator.Evaluate(Loans.AtRatio(loanRatio, longest + 1, carAgeInYears)).IsValid.Should().BeFalse();
    }
}
