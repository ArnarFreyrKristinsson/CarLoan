using CarLoan.Domain.Calculators;

namespace CarLoan.Domain.Tests;

public class LoanCalculatorTests
{
    private readonly LoanCalculator _loanCalculator = new();

    [Fact]
    public void CalculateAnnuityPayment_ThrowsArgumentNullException_WhenTermsIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _loanCalculator.CalculateAnnuityPayment(null!));
    }

    [Fact]
    public void CalculateAnnuityPayment_ThrowsArgumentOutOfRangeException_WhenLoanPeriodIsZero()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _loanCalculator.CalculateAnnuityPayment(new AnnuityTerms(1_500_000m, 11.45m, 0)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-11.45)]
    public void CalculateAnnuityPayment_ThrowsArgumentOutOfRangeException_WhenInterestRateIsZeroOrNegative(decimal interestRate)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _loanCalculator.CalculateAnnuityPayment(new AnnuityTerms(1_500_000m, interestRate, 6)));
    }

    // lykill.md §7. 1 month: 1,200,000 × 0.01 × 1.01 ÷ 0.01 = 1,212,000. 2 months: 609,014.925… rounds to
    // 609,014.93. 6 months: 258,415.0257… rounds to 258,415.03. 84 months: the reference example, before
    // the payment fee.
    [Theory]
    [InlineData(1_200_000, 12, 1, 1_212_000.00)]
    [InlineData(1_200_000, 12, 2, 609_014.93)]
    [InlineData(1_500_000, 11.45, 6, 258_415.03)]
    [InlineData(4_065_500, 10.95, 84, 69_504.43)]
    public void CalculateAnnuityPayment_ReturnsAnnuityRoundedToTwoDecimals_WhenTermsProvided(
        decimal principal, decimal interestRate, int loanPeriodInMonths, decimal expected)
    {
        Assert.Equal(expected, _loanCalculator.CalculateAnnuityPayment(new AnnuityTerms(principal, interestRate, loanPeriodInMonths)));
    }

    [Fact]
    public void CalculateTotalInterest_ReturnsPaymentsLessPrincipal_WhenTermsProvided()
    {
        // lykill.md §7 example and P5: 69,504.43 × 84 − 4,065,500 = 1,772,872.12.
        Assert.Equal(1_772_872.12m, _loanCalculator.CalculateTotalInterest(new AnnuityTerms(4_065_500m, 10.95m, 84)));
    }

    [Fact]
    public void CalculateTotalInterest_ThrowsArgumentNullException_WhenTermsIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _loanCalculator.CalculateTotalInterest(null!));
    }
}
