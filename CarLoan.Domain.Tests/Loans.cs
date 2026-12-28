using CarLoan.Domain.Models;

namespace CarLoan.Domain.Tests;

internal static class Loans
{
    public const decimal PurchasePrice = 2_000_000m;

    public static Loan Create(
        decimal purchasePrice = PurchasePrice,
        decimal downPayment = 1_000_000m,
        int loanPeriodInMonths = 84,
        CarCondition condition = CarCondition.New,
        VehicleCategory category = VehicleCategory.PetrolOrDiesel,
        int carAgeInYears = 0) =>
        new(new LoanTerms(purchasePrice, downPayment, loanPeriodInMonths), new Car(condition, category, carAgeInYears));

    public static Loan AtRatio(
        decimal loanRatio,
        int loanPeriodInMonths,
        int carAgeInYears = 0,
        CarCondition condition = CarCondition.Used) =>
        Create(
            downPayment: PurchasePrice - (PurchasePrice * loanRatio / 100m),
            loanPeriodInMonths: loanPeriodInMonths,
            condition: condition,
            carAgeInYears: carAgeInYears);
}
