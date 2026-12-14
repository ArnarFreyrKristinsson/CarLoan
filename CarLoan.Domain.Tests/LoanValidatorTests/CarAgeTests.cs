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

    // Both ages break a used-car cap (20 + 7 > 20; 12 + 7 > 12 above 80%), so only the new-car exemption passes them.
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
    [InlineData(50, 84, 20)]
    public void Evaluate_IsNotValid_WhenCombinedYearsExceedStandardLimit(decimal loanRatio, int loanPeriodInMonths, int carAgeInYears)
    {
        var result = _validator.Evaluate(Loans.AtRatio(loanRatio, loanPeriodInMonths, carAgeInYears));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Evaluate_UsesFractionalTermYears_WhenLoanPeriodIsNotWholeYears()
    {
        // 30 months is 2.5 years; 9 + 2.5 = 11.5, within the high-ratio limit of 12.
        var result = _validator.Evaluate(Loans.AtRatio(85m, 30, 9));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Evaluate_ReturnsHighRatioLimitParameters_WhenHighRatioLimitExceeded()
    {
        // C1: 6 + 7 = 13 > 12. At 80% or below, C2's limit is 20 years: it allows (20 − 6) × 12 = 168 months and T2 caps that at 84.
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
    // C1 at 85%: 8 + 7 = 15 > 12. Within 80%: C2 (20 − 8) × 12 = 144, T2 caps at 84.
    [InlineData(85, 84, 8, 84)]
    // C1 at 80.01%: 13 + 1 = 14 > 12. Within 80%: C2 (20 − 13) × 12 = 84, T2 84.
    [InlineData(80.01, 12, 13, 84)]
    // C1 at 90%: 14 + 1 = 15 > 12. Within 80%: C2 (20 − 14) × 12 = 72, under T2's 84.
    [InlineData(90, 12, 14, 72)]
    // C1 at 85%: 15 + 1 = 16 > 12. Within 80%: C2 (20 − 15) × 12 = 60, under T2's 84.
    [InlineData(85, 12, 15, 60)]
    // C1 at 85%: 19 + 1 = 20 > 12. Within 80%: C2 (20 − 19) × 12 = 12.
    [InlineData(85, 12, 19, 12)]
    // C1 at 85%: 20 + 1 = 21 > 12. Within 80%: C2 (20 − 20) × 12 = 0, no term left.
    [InlineData(85, 12, 20, 0)]
    // C1 at 85%: 25 + 1 = 26 > 12. Within 80%: C2 is already broken by the age alone, so 0.
    [InlineData(85, 12, 25, 0)]
    public void Evaluate_ReturnsLongestTermWithinThreshold_WhenRatioAboveThreshold(
        decimal loanRatio, int loanPeriodInMonths, int carAgeInYears, int expectedMonths)
    {
        var result = _validator.Evaluate(Loans.AtRatio(loanRatio, loanPeriodInMonths, carAgeInYears));

        Assert.False(result.IsValid);
        result.Parameters![LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold].Should().Be(expectedMonths);
    }

    [Fact]
    public void Evaluate_ReturnsLongestTermWithinThresholdFromLendersTermLimit_WhenTermLimitIsShorter()
    {
        // A lender whose term limit at or below 80% is 60 months: C2 allows (20 − 8) × 12 = 144, the term limit caps it at 60.
        var validator = new CarAgeValidator(_defaultLimits, new LoanPeriodLimits(80m, 60, 48));

        var result = validator.Evaluate(Loans.AtRatio(85m, 60, 8));

        result.Parameters![LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold].Should().Be(60m);
    }

    [Fact]
    public void Evaluate_ReturnsLendersCombinedYearsWithinThreshold_WhenRatioAboveThreshold()
    {
        // A lender whose limit at or below 80% is 15 years: a car 20 years old at 85% is told 15, not Lykill's 20.
        var validator = new CarAgeValidator(new CarAgeLimits(80m, 12, 15), _defaultPeriodLimits);

        var result = validator.Evaluate(Loans.AtRatio(85m, 12, 20));

        result.Parameters![LoanRuleParameter.MaximumCombinedYearsWithinThreshold].Should().Be(15m);
    }

    [Fact]
    public void Evaluate_ReturnsStandardLimitParameters_WhenStandardLimitExceededAtThreshold()
    {
        // C2 at exactly 80%: 14 + 7 = 21 > 20; at the threshold the set stays without either within-threshold value.
        var result = _validator.Evaluate(Loans.AtRatio(80m, 84, 14));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumCombinedYears] = 20m,
            [LoanRuleParameter.LoanRatioThreshold] = 80m,
            [LoanRuleParameter.CombinedYears] = 21m
        });
    }

    [Fact]
    public void Evaluate_ReturnsStandardLimitParameters_WhenStandardLimitExceeded()
    {
        var result = _validator.Evaluate(Loans.AtRatio(50m, 84, 20));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumCombinedYears] = 20m,
            [LoanRuleParameter.LoanRatioThreshold] = 80m,
            [LoanRuleParameter.CombinedYears] = 27m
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
        // C1 above 80%: (12 − 8) × 12 = 48 and (12 − 11) × 12 = 12. C2 at 80%: (20 − 8) × 12 = 144.
        Assert.Equal(expectedMonths, _validator.MaximumLoanPeriodInMonths(Loans.AtRatio(loanRatio, 60, carAgeInYears)));
    }

    [Theory]
    [InlineData(85, 12)]
    [InlineData(85, 13)]
    [InlineData(80, 20)]
    public void MaximumLoanPeriodInMonths_ReturnsZero_WhenUsedCarAtOrPastCap(decimal loanRatio, int carAgeInYears)
    {
        // C1: a 12-year-old car leaves no term under the 12-year cap; C2 the same at 20.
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
