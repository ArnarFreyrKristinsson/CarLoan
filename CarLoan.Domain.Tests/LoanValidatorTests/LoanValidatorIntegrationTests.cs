using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Domain.Tests.LoanValidatorTests;

public class LoanValidatorIntegrationTests
{
    private static readonly ILoanRule[] _allRules =
    [
        new MinimumLoanAmountValidator(750_000m),
        new MaximumLoanAmountValidator(30_000_000m),
        new MinimumLoanPeriodValidator(6),
        new MinimumDownPaymentValidator(150_000m),
        new MaximumLoanRatioValidator(90m),
        new MaximumLoanPeriodValidator(new LoanPeriodLimits(80m, 84, 72)),
        new CarAgeValidator(new CarAgeLimits(80m, 12, 20), new LoanPeriodLimits(80m, 84, 72))
    ];

    private readonly LoanValidator _validator = new(_allRules);

    private static IEnumerable<LoanRuleCode> FailedCodes(IEnumerable<LoanRuleResult> results) =>
        results.Where(result => !result.IsValid).Select(result => result.Code);

    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenRulesIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new LoanValidator(null!));
    }

    [Fact]
    public void Constructor_ThrowsArgumentException_WhenRulesContainsNullEntry()
    {
        Assert.Throws<ArgumentException>(() => new LoanValidator([new MinimumLoanPeriodValidator(6), null!]));
    }

    [Fact]
    public void Validate_ReturnsPassingResultForEveryRule_WhenLoanWithinEveryLimit()
    {
        var expectedResults = new[]
        {
            LoanRuleResult.Create(LoanRuleCode.MinimumLoanAmount, true),
            LoanRuleResult.Create(LoanRuleCode.MaximumLoanAmount, true),
            LoanRuleResult.Create(LoanRuleCode.MinimumLoanPeriod, true),
            LoanRuleResult.Create(LoanRuleCode.MinimumDownPayment, true),
            LoanRuleResult.Create(LoanRuleCode.MaximumLoanRatio, true),
            LoanRuleResult.Create(LoanRuleCode.MaximumLoanPeriod, true),
            LoanRuleResult.Create(LoanRuleCode.CarAge, true),
        };

        _validator.Validate(Loans.Create(downPayment: 200_000m, loanPeriodInMonths: 36)).Should().BeEquivalentTo(expectedResults);
    }

    [Fact]
    public void Validate_ContainsOnlyMinimumLoanAmountFailure_WhenLoanAmountTooLow()
    {
        var results = _validator.Validate(Loans.Create(purchasePrice: 800_000m, downPayment: 200_000m, loanPeriodInMonths: 36));

        FailedCodes(results).Should().Equal(LoanRuleCode.MinimumLoanAmount);
    }

    [Fact]
    public void Validate_ContainsOnlyMinimumDownPaymentFailure_WhenDownPaymentTooLow()
    {
        var results = _validator.Validate(Loans.Create(purchasePrice: 900_000m, downPayment: 100_000m, loanPeriodInMonths: 36));

        FailedCodes(results).Should().Equal(LoanRuleCode.MinimumDownPayment);
    }

    [Fact]
    public void Validate_ContainsOnlyMinimumLoanPeriodFailure_WhenLoanPeriodTooShort()
    {
        var results = _validator.Validate(Loans.Create(downPayment: 200_000m, loanPeriodInMonths: 3));

        FailedCodes(results).Should().Equal(LoanRuleCode.MinimumLoanPeriod);
    }

    [Fact]
    public void Validate_ContainsOnlyMaximumLoanPeriodFailure_WhenLoanPeriodTooLong()
    {
        var results = _validator.Validate(Loans.Create(downPayment: 200_000m, loanPeriodInMonths: 85));

        FailedCodes(results).Should().Equal(LoanRuleCode.MaximumLoanPeriod);
    }

    [Fact]
    public void Validate_ContainsOnlyMaximumLoanRatioFailure_WhenNewCarLoanRatioTooHighWithinTerm()
    {
        var results = _validator.Validate(Loans.Create(downPayment: 150_000m, loanPeriodInMonths: 60));

        FailedCodes(results).Should().Equal(LoanRuleCode.MaximumLoanRatio);
    }

    [Fact]
    public void Validate_ContainsMultipleFailures_WhenMultipleRulesViolated()
    {
        var results = _validator.Validate(Loans.Create(purchasePrice: 800_000m, downPayment: 100_000m, loanPeriodInMonths: 3));

        FailedCodes(results).Should().BeEquivalentTo([LoanRuleCode.MinimumLoanAmount, LoanRuleCode.MinimumDownPayment, LoanRuleCode.MinimumLoanPeriod]);
    }
}
