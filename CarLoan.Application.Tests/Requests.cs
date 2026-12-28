using CarLoan.Application.Requests;

namespace CarLoan.Application.Tests;

internal static class Requests
{
    public const RequestedCarCondition UnsupportedCarCondition = (RequestedCarCondition)999;
    public const RequestedVehicleCategory UnsupportedVehicleCategory = (RequestedVehicleCategory)999;

    public static LoanRequest Create(
        decimal purchasePrice = 2_000_000m,
        decimal downPayment = 500_000m,
        int loanPeriodInMonths = 60,
        RequestedCarCondition carCondition = RequestedCarCondition.New,
        RequestedVehicleCategory vehicleCategory = RequestedVehicleCategory.PetrolOrDiesel,
        int? carAgeInYears = 0) =>
        new(purchasePrice, downPayment, loanPeriodInMonths, carCondition, vehicleCategory, carAgeInYears);
}
