using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Domain.Tests;

public class LenderProfileTests
{
    private static readonly LoanInterestRateProvider _defaultRateProvider =
        new(new RateTable([new RateTier(90m, 12.20m)]),
            new RateTable([new RateTier(90m, 11.50m)]));

    private static readonly OriginationFeeCalculator _defaultFeeCalculator =
        new(new OriginationFeeSettings([new FeeTier(84, 3.20m)], 18_000m, 50m, 1.00m, 6));

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenNameIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new LenderProfile(null!, [new MinimumLoanPeriodValidator(6)], _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenRulesIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new LenderProfile("Lender", null!, _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenRateProviderIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6)], null!, _defaultFeeCalculator, 1_500m, 120m));
    }

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenFeeCalculatorIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6)], _defaultRateProvider, null!, 1_500m, 120m));
    }

    [Fact]
    public void Constructor_ThrowsArgumentException_WhenRulesContainsNullEntry()
    {
        Assert.Throws<ArgumentException>(() =>
            new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6), null!], _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m));
    }

    // docs/api-contract.md, "Engine entry point": a lender profile built with an invalid value is
    // a programming error, and "the exception a guard throws names the parameter the guard was
    // given: its ParamName is part of the behaviour". The invalid value here is the Rules
    // argument, so the exception must name Rules, not a parameter of whatever the guard calls.
    [Fact]
    public void Constructor_ThrowsArgumentNullExceptionNamingRules_WhenRulesIsNull()
    {
        var act = () => new LenderProfile("Lender", null!, _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m);

        act.Should().ThrowExactly<ArgumentNullException>().WithParameterName(nameof(LenderProfile.Rules));
    }

    [Fact]
    public void Constructor_CreatesProfile_WhenValidValuesProvided()
    {
        var profile = new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6)], _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m);

        Assert.Equal("Lender", profile.Name);
        Assert.Single(profile.Rules);
        Assert.Same(_defaultRateProvider, profile.RateProvider);
        Assert.Same(_defaultFeeCalculator, profile.FeeCalculator);
        Assert.Equal(1_500m, profile.RegistrationFee);
        Assert.Equal(120m, profile.PaymentFee);
    }

    // lykill.md RF1: a fee added on top of the loan; a lender with none has 0, never less.
    [Theory]
    [InlineData(-0.01)]
    [InlineData(-1_500)]
    public void Constructor_ThrowsArgumentOutOfRangeExceptionNamingRegistrationFee_WhenNegative(decimal registrationFee)
    {
        var act = () => new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6)], _defaultRateProvider, _defaultFeeCalculator, registrationFee, 120m);

        act.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName(nameof(LenderProfile.RegistrationFee));
    }

    [Fact]
    public void Constructor_AcceptsRegistrationFee_WhenZero()
    {
        var profile = new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6)], _defaultRateProvider, _defaultFeeCalculator, 0m, 120m);

        Assert.Equal(0m, profile.RegistrationFee);
    }

    // lykill.md P6: a fee added to each monthly payment; a lender with none has 0, never less.
    [Theory]
    [InlineData(-0.01)]
    [InlineData(-120)]
    public void Constructor_ThrowsArgumentOutOfRangeExceptionNamingPaymentFee_WhenNegative(decimal paymentFee)
    {
        var act = () => new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6)], _defaultRateProvider, _defaultFeeCalculator, 1_500m, paymentFee);

        act.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName(nameof(LenderProfile.PaymentFee));
    }

    [Fact]
    public void Constructor_AcceptsPaymentFee_WhenZero()
    {
        var profile = new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6)], _defaultRateProvider, _defaultFeeCalculator, 1_500m, 0m);

        Assert.Equal(0m, profile.PaymentFee);
    }

    [Fact]
    public void Bounds_CombinesTheLimitsOfEveryBoundingRule_WhenRulesBoundTheLoan()
    {
        // lykill.md A1 750,000, A2 150,000, T4 6 months, T1/T2 84 months; the ratio and car-age rules set none of these.
        var profile = new LenderProfile(
            "Lender",
            [
                new MinimumLoanAmountValidator(750_000m),
                new MaximumLoanRatioValidator(90m),
                new MinimumDownPaymentValidator(150_000m),
                new MinimumLoanPeriodValidator(6),
                new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 84, 72)),
                new CarAgeValidator(new CarAgeLimits(80m, 12, 20), new LoanPeriodLimits(80m, 84, 72))
            ],
            _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m);

        profile.Bounds.Should().Be(new LenderBounds(750_000m, 150_000m, 6, 84));
    }

    [Fact]
    public void Bounds_IsNone_WhenNoRuleBoundsTheLoan()
    {
        var profile = new LenderProfile("Lender", [new MaximumLoanRatioValidator(90m)], _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m);

        profile.Bounds.Should().Be(LenderBounds.None);
    }

    [Fact]
    public void Validator_ReturnsOneResultPerRule_WhenLoanValidated()
    {
        var profile = new LenderProfile(
            "Lender",
            [new MinimumLoanPeriodValidator(6), new MinimumDownPaymentValidator(150_000m)],
            _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m);

        // A 4-month loan with 100,000 down breaks T4 and A2.
        profile.Validator.Validate(Loans.Create(downPayment: 100_000m, loanPeriodInMonths: 4))
            .Select(result => (result.Code, result.IsValid))
            .Should().Equal((LoanRuleCode.MinimumLoanPeriod, false), (LoanRuleCode.MinimumDownPayment, false));
    }

    [Fact]
    public void MaximumLoanPeriodInMonths_ReturnsTightestCap_WhenSeveralRulesCapTheTerm()
    {
        // A used 8-year-old car at 85%: T3 caps the term at 72 months, C1 at (12 − 8) × 12 = 48.
        var profile = new LenderProfile(
            "Lender",
            [new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 84, 72)), new CarAgeValidator(new CarAgeLimits(80m, 12, 20), new LoanPeriodLimits(80m, 84, 72))],
            _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m);

        profile.MaximumLoanPeriodInMonths(Loans.AtRatio(85m, 60, 8)).Should().Be(48);
    }

    [Fact]
    public void Constructor_KeepsTheRulesItWasGiven_WhenThePassedListChangesAfterwards()
    {
        List<ILoanRule> rules = [new MinimumLoanPeriodValidator(6)];
        var profile = new LenderProfile("Lender", rules, _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m);

        // lykill.md T1/T2 cap the term at 84 months; added late, it must reach no part of the profile.
        rules.Add(new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 84, 72)));

        profile.Validator.Validate(Loans.Create()).Should().ContainSingle();
        profile.Bounds.Should().Be(LenderBounds.None with { MinimumLoanPeriodInMonths = 6 });
        profile.MaximumLoanPeriodInMonths(Loans.Create()).Should().BeNull();
    }

    [Fact]
    public void MaximumLoanPeriodInMonths_ReturnsNull_WhenNoRuleCapsTheTerm()
    {
        var profile = new LenderProfile("Lender", [new MinimumLoanPeriodValidator(6)], _defaultRateProvider, _defaultFeeCalculator, 1_500m, 120m);

        profile.MaximumLoanPeriodInMonths(Loans.Create()).Should().BeNull();
    }
}
