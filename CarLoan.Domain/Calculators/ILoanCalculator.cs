namespace CarLoan.Domain.Calculators;

public interface ILoanCalculator
{
    /// <summary>
    /// Works out the equal monthly instalment that pays off a loan, the largest part of the monthly payment
    /// the buyer sees.
    /// </summary>
    decimal CalculateAnnuityPayment(AnnuityTerms terms);

    /// <summary>
    /// Works out what borrowing costs over the whole term, so the buyer sees more than the monthly payment.
    /// </summary>
    decimal CalculateTotalInterest(AnnuityTerms terms);
}
