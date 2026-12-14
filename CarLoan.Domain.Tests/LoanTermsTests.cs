using CarLoan.Domain.Models;

namespace CarLoan.Domain.Tests;

public class LoanTermsTests
{
    [Fact]
    public void LoanAmount_IsPurchasePriceLessDownPayment_WhenLoanTermsProvided()
    {
        // lykill.md §1: loan amount is purchase price minus down payment, before any fee.
        var loanTerms = new LoanTerms(20000m, 5000m, 7);

        Assert.Equal(15000m, loanTerms.LoanAmount);
    }

    [Fact]
    public void LoanRatio_IsLoanAmountAsPercentOfPurchasePrice_WhenLoanTermsProvided()
    {
        // lykill.md §1: 15,000 of 20,000 is 75%.
        var loanTerms = new LoanTerms(20000m, 5000m, 7);

        Assert.Equal(75m, loanTerms.LoanRatio);
    }
}
