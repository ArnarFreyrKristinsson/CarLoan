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
        Assert.Equal(1_772_872.12m, _loanCalculator.CalculateTotalInterest(new AnnuityTerms(4_065_500m, 10.95m, 84)));
    }

    [Fact]
    public void CalculateTotalInterest_ThrowsArgumentNullException_WhenTermsIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => _loanCalculator.CalculateTotalInterest(null!));
    }
}
