using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;

namespace CarLoan.Domain.Pricing;

public interface ILoanPricer
{
    LoanPrice Price(LenderProfile lender, Loan loan);
}
