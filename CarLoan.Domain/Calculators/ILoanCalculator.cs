using CarLoan.Domain.Models;

namespace CarLoan.Domain.Calculators;

public interface ILoanCalculator
{
    decimal CalculateAnnuityPayment(LoanTerms loanTerms);

    decimal CalculateTotalInterest(LoanTerms loanTerms);
}
