using CarLoan.Domain.Models;
using Xunit;

namespace CarLoan.Domain.Tests;

public class LoanTermsTests
{
    [Fact]
    public void LoanAmount_CorrectValue_WhenLoanTermsProvided()
    {
        var loanTerms = new LoanTerms(20000m, 5000m, 7, 10.35m);

        Assert.Equal(15000m, loanTerms.LoanAmount);
    }

    [Fact]
    public void LoanRatio_CorrectValue_WhenLoanTermsProvided()
    {
        var loanTerms = new LoanTerms(20000m, 5000m, 7, 10.35m);

        Assert.Equal(75m, loanTerms.LoanRatio);
    }

    [Fact]
    public void Principal_EqualsLoanAmount_WhenNoOriginationFeeApplied()
    {
        var loanTerms = new LoanTerms(20000m, 5000m, 7, 10.35m);

        Assert.Equal(15000m, loanTerms.Principal);
    }

    [Fact]
    public void Principal_AddsOriginationFeeOnTop_WhenOriginationFeeApplied()
    {
        var loanTerms = new LoanTerms(20000m, 5000m, 7, 10.35m, OriginationFee: 450m);

        Assert.Equal(15450m, loanTerms.Principal);
    }

    [Fact]
    public void Principal_AddsRegistrationFeeOnTop_WhenRegistrationFeeApplied()
    {
        // lykill.md P2: loan amount plus the origination fee (F5) and the registration fee (RF1).
        var loanTerms = new LoanTerms(20000m, 5000m, 7, 10.35m, OriginationFee: 450m, RegistrationFee: 1_500m);

        Assert.Equal(16950m, loanTerms.Principal);
    }

    [Fact]
    public void LoanAmount_IgnoresBothFees_WhenFeesApplied()
    {
        // lykill.md §1: every amount and ratio check runs on the pre-fee loan amount.
        var loanTerms = new LoanTerms(20000m, 5000m, 7, 10.35m, OriginationFee: 450m, RegistrationFee: 1_500m);

        Assert.Equal(15000m, loanTerms.LoanAmount);
    }

    [Fact]
    public void LoanRatio_IgnoresOriginationFee_WhenOriginationFeeApplied()
    {
        var loanTerms = new LoanTerms(20000m, 5000m, 7, 10.35m, OriginationFee: 450m);

        Assert.Equal(75m, loanTerms.LoanRatio);
    }
}
