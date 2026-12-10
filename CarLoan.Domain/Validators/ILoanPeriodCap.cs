using CarLoan.Domain.Models;

namespace CarLoan.Domain.Validators;

public interface ILoanPeriodCap
{
    int? MaximumLoanPeriodInMonths(Loan loan);
}
