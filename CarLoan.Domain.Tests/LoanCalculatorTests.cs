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
    [InlineData(1, 1_212_000.00)]
    [InlineData(2, 609_014.93)]
    public void CalculateAnnuityPayment_CompoundsMonthlyRateOverEveryPayment_WhenTermIsShort(int loanPeriodInMonths, decimal expected)
    {
        // lykill.md §7 at 12%, r = 0.01, on 1,200,000. n = 1: 1,200,000 × 0.01 × 1.01 ÷ 0.01 = 1,212,000.
        // n = 2: 1,200,000 × 0.01 × 1.0201 ÷ 0.0201 = 609,014.925…, rounded to 609,014.93.
        Assert.Equal(expected, _loanCalculator.CalculateAnnuityPayment(new AnnuityTerms(1_200_000m, 12m, loanPeriodInMonths)));
    }

    [Fact]
    public void CalculateAnnuityPayment_ReturnsAnnuityRoundedToTwoDecimals_WhenTermIsSixMonths()
    {
        // lykill.md §7: r = 0.1145 ÷ 12, n = 6, on 1,500,000: 258,415.0257…, rounded to 258,415.03.
        Assert.Equal(258_415.03m, _loanCalculator.CalculateAnnuityPayment(new AnnuityTerms(1_500_000m, 11.45m, 6)));
    }

    [Fact]
    public void CalculateAnnuityPayment_ReturnsLykillsExamplePayment_WhenReferenceExampleRequested()
    {
        // lykill.md §7 example: 4,065,500 at 10.95% over 84 months is 69,504.43 a month before the payment fee.
        Assert.Equal(69_504.43m, _loanCalculator.CalculateAnnuityPayment(new AnnuityTerms(4_065_500m, 10.95m, 84)));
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
