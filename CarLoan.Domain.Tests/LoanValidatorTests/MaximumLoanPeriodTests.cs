using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Domain.Tests.LoanValidatorTests;

public class MaximumLoanPeriodTests
{
    private static readonly LoanPeriodLimits _defaultLimits = new(80m, 84, 72);
    private readonly MaximumLoanPeriodValidator _validator = new(_defaultLimits);

    private static Loan CreateLoan(CarCondition condition, int loanPeriodInMonths, decimal downPayment) =>
        Loans.Create(downPayment: downPayment, loanPeriodInMonths: loanPeriodInMonths, condition: condition);

    [Fact]
    public void Evaluate_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Evaluate(null!));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenLimitsIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new MaximumLoanPeriodValidator(null!));
    }

    [Theory]
    [InlineData(CarCondition.New, 84, 200000)]
    [InlineData(CarCondition.New, 72, 200000)]
    [InlineData(CarCondition.New, 84, 400000)]
    [InlineData(CarCondition.Used, 72, 200000)]
    [InlineData(CarCondition.Used, 60, 200000)]
    [InlineData(CarCondition.Used, 84, 400000)]
    [InlineData(CarCondition.Used, 72, 400000)]
    [InlineData(CarCondition.Used, 73, 400000)]
    [InlineData(CarCondition.New, 84, 300000)]
    [InlineData(CarCondition.New, 84, 1000000)]
    [InlineData(CarCondition.Used, 84, 1000000)]
    public void Evaluate_IsValid_WhenLoanPeriodIsWithinMaximum(CarCondition carCondition, int loanPeriodInMonths, decimal downPayment)
    {
        var result = _validator.Evaluate(CreateLoan(carCondition, loanPeriodInMonths, downPayment));

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MaximumLoanPeriod, result.Code);
    }

    [Theory]
    [InlineData(CarCondition.New, 84)]
    [InlineData(CarCondition.New, 60)]
    [InlineData(CarCondition.Used, 72)]
    public void Evaluate_IsValid_WhenLoanRatioIsJustAboveNinetyPercentWithinTerm(CarCondition carCondition, int loanPeriodInMonths)
    {
        // 1,800,000.01 of 2,000,000 breaks the 90% cap of T1/T3, but that cap is MaximumLoanRatio's
        // to report. This rule judges the term alone.
        var result = _validator.Evaluate(CreateLoan(carCondition, loanPeriodInMonths, 199_999.99m));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(CarCondition.Used, 84, 200000)]
    [InlineData(CarCondition.Used, 85, 200000)]
    [InlineData(CarCondition.Used, 85, 600000)]
    [InlineData(CarCondition.New, 85, 200000)]
    [InlineData(CarCondition.Used, 73, 200000)]
    [InlineData(CarCondition.New, 85, 400000)]
    [InlineData(CarCondition.Used, 85, 400000)]
    [InlineData(CarCondition.Used, 73, 300000)]
    public void Evaluate_IsNotValid_WhenLoanPeriodExceedsMaximum(CarCondition carCondition, int loanPeriodInMonths, decimal downPayment)
    {
        var result = _validator.Evaluate(CreateLoan(carCondition, loanPeriodInMonths, downPayment));

        Assert.False(result.IsValid);
        Assert.Equal(LoanRuleCode.MaximumLoanPeriod, result.Code);
    }

    [Fact]
    public void Evaluate_ReturnsGeneralLimitParameters_WhenGeneralLimitsExceeded()
    {
        var result = _validator.Evaluate(CreateLoan(CarCondition.New, 85, 200_000m));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumLoanPeriodMonths] = 84m
        });
    }

    [Fact]
    public void Evaluate_ReturnsUsedCarLimitParameters_WhenUsedCarLimitsExceeded()
    {
        var result = _validator.Evaluate(CreateLoan(CarCondition.Used, 73, 300_000m));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.LoanRatioThreshold] = 80m,
            [LoanRuleParameter.MaximumLoanPeriodMonths] = 72m
        });
    }

    [Theory]
    [InlineData(300000)]
    [InlineData(200000)]
    public void Evaluate_ReturnsUsedCarLimitParameters_WhenUsedCarAboveThresholdAlsoExceedsGeneralLimit(decimal downPayment)
    {
        // 85% and 90% are in T3's band, so 85 months breaks T3's 72 as well as T2's 84; the band's 72 applies.
        var result = _validator.Evaluate(CreateLoan(CarCondition.Used, 85, downPayment));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.LoanRatioThreshold] = 80m,
            [LoanRuleParameter.MaximumLoanPeriodMonths] = 72m
        });
    }

    [Fact]
    public void Evaluate_ReturnsGeneralLimitParameters_WhenUsedCarAtThresholdExceedsGeneralLimit()
    {
        // 400,000 down is exactly 80%, inside T2, so the general 84 applies.
        var result = _validator.Evaluate(CreateLoan(CarCondition.Used, 85, 400_000m));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumLoanPeriodMonths] = 84m
        });
    }

    [Theory]
    [InlineData(96)]
    [InlineData(84)]
    public void Evaluate_ReturnsGeneralLimitParameters_WhenUsedCarBandIsNotTighter(int usedCarMaximumMonths)
    {
        // The band's set is reported only when its limit is the tighter one (api-contract.md); a band
        // equal to or longer than the general 84 leaves the general limit as the one broken at 85%.
        var validator = new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 84, usedCarMaximumMonths));

        var result = validator.Evaluate(CreateLoan(CarCondition.Used, 85, 300_000m));

        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumLoanPeriodMonths] = 84m
        });
    }

    [Fact]
    public void Evaluate_ReturnsNullParameters_WhenLoanPeriodIsValid()
    {
        var result = _validator.Evaluate(Loans.Create());

        Assert.Null(result.Parameters);
    }

    [Fact]
    public void Evaluate_IsNotValid_WhenLoanPeriodExceedsConfiguredLimit()
    {
        var validator = new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 60, 48));

        var result = validator.Evaluate(CreateLoan(CarCondition.New, 72, 1_000_000m));

        Assert.False(result.IsValid);
        result.Parameters.Should().BeEquivalentTo(new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumLoanPeriodMonths] = 60m
        });
    }

    [Theory]
    [InlineData(CarCondition.New, 300000, 84)]
    [InlineData(CarCondition.Used, 400000, 84)]
    [InlineData(CarCondition.Used, 300000, 72)]
    public void MaximumLoanPeriodInMonths_ReturnsLongestAllowedTerm_WhenLoanTermsProvided(
        CarCondition carCondition, decimal downPayment, int expectedMonths)
    {
        // T1 new: 84. T2 used at 80%: 84. T3 used at 85%: 72. The loan's own 84-month term plays no part.
        Assert.Equal(expectedMonths, _validator.MaximumLoanPeriodInMonths(CreateLoan(carCondition, 84, downPayment)));
    }

    [Fact]
    public void MaximumLoanPeriodInMonths_ThrowsArgumentNullException_WhenLoanIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.MaximumLoanPeriodInMonths(null!));
    }

    [Theory]
    [InlineData(80, 84, 72, CarCondition.New, 300000)]
    [InlineData(80, 84, 72, CarCondition.Used, 400000)]
    [InlineData(80, 84, 72, CarCondition.Used, 300000)]
    [InlineData(80, 84, 96, CarCondition.Used, 300000)]
    [InlineData(70, 60, 36, CarCondition.Used, 500000)]
    [InlineData(70, 60, 36, CarCondition.Used, 700000)]
    public void MaximumLoanPeriodInMonths_ReturnsTermWhereEvaluateStartsFailing_WhenLimitsVary(
        int usedCarLoanRatioThreshold, int maximumMonths, int usedCarMaximumMonths, CarCondition carCondition, decimal downPayment)
    {
        var validator = new MaximumLoanPeriodValidator(new LoanPeriodLimits(usedCarLoanRatioThreshold, maximumMonths, usedCarMaximumMonths));

        int longest = validator.MaximumLoanPeriodInMonths(CreateLoan(carCondition, 12, downPayment))!.Value;

        validator.Evaluate(CreateLoan(carCondition, longest, downPayment)).IsValid.Should().BeTrue();
        validator.Evaluate(CreateLoan(carCondition, longest + 1, downPayment)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(null, 84)]
    [InlineData(96, 84)]
    [InlineData(72, 72)]
    public void Narrow_KeepsTheShorterGeneralMaximumLoanPeriod_WhenBoundsAlreadyHaveOne(int? existing, int expected)
    {
        // The general limit (T1/T2, 84) is the longest term for any car; the used-car band (T3) only shortens it.
        _validator.Narrow(LenderBounds.None with { MaximumLoanPeriodInMonths = existing })
            .Should().Be(LenderBounds.None with { MaximumLoanPeriodInMonths = expected });
    }

    [Fact]
    public void Narrow_ThrowsArgumentNullException_WhenBoundsIsNull()
    {
        // api-contract.md: a null input is a programming error and throws; like Evaluate and
        // MaximumLoanPeriodInMonths, Narrow rejects it up front as ArgumentNullException naming the parameter.
        var act = () => _validator.Narrow(null!);

        act.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("bounds");
    }
}
