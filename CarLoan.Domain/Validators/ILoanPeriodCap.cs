using CarLoan.Domain.Models;

namespace CarLoan.Domain.Validators;

public interface ILoanPeriodCap
{
    /// <summary>
    /// Gives the longest term a rule allows for a loan, so the buyer can see the limit on the term slider
    /// and not only after breaking it.
    /// </summary>
    int? MaximumLoanPeriodInMonths(Loan loan);
}
