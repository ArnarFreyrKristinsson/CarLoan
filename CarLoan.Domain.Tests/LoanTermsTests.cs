using CarLoan.Domain.Models;

namespace CarLoan.Domain.Tests;

public class LoanTermsTests
{
    [Fact]
    public void LoanAmount_IsPurchasePriceLessDownPayment_WhenLoanTermsProvided()
    {
        var loanTerms = new LoanTerms(20000m, 5000m, 7);

        Assert.Equal(15000m, loanTerms.LoanAmount);
    }

    [Fact]
    public void LoanRatio_IsLoanAmountAsPercentOfPurchasePrice_WhenLoanTermsProvided()
    {
        var loanTerms = new LoanTerms(20000m, 5000m, 7);

        Assert.Equal(75m, loanTerms.LoanRatio);
    }
}
