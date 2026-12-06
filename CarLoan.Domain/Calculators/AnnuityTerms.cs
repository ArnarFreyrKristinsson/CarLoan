namespace CarLoan.Domain.Calculators;

public sealed record AnnuityTerms(decimal Principal, decimal InterestRate, int LoanPeriodInMonths);
