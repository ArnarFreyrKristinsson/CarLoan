using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;

namespace CarLoan.Domain.Pricing;

public interface ILoanPricer
{
    /// <summary>
    /// Puts a lender's full price on a loan, so the buyer sees every cost behind the monthly payment.
    /// </summary>
    LoanPrice Price(LenderProfile lender, Loan loan);
}
