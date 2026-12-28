namespace CarLoan.Domain.Calculators;

public interface ILoanCalculator
{
    decimal CalculateAnnuityPayment(AnnuityTerms terms);

    decimal CalculateTotalInterest(AnnuityTerms terms);
}
