using CarLoan.Application.Requests;
using CarLoan.Domain.Models;

namespace CarLoan.Application.Mapping;

// Maps only requests LoanRequestValidator has passed, so it repeats none of its checks.
internal static class LoanRequestMapper
{
    public static Loan ToLoan(LoanRequest request) =>
        new(
            new LoanTerms(request.PurchasePrice, request.DownPayment, request.LoanPeriodInMonths),
            new Car(
                ToCarCondition(request.CarCondition),
                ToVehicleCategory(request.VehicleCategory),
                ToCarAge(request)));

    // A new car's age is never checked, so the Domain gets 0 whatever the request sent.
    private static int ToCarAge(LoanRequest request) =>
        request.CarCondition == RequestedCarCondition.Used
            ? request.CarAgeInYears ?? throw new ArgumentOutOfRangeException(nameof(request), request.CarAgeInYears, null)
            : 0;

    private static CarCondition ToCarCondition(RequestedCarCondition condition) =>
        condition switch
        {
            RequestedCarCondition.New => CarCondition.New,
            RequestedCarCondition.Used => CarCondition.Used,
            _ => throw new ArgumentOutOfRangeException(nameof(condition), condition, null)
        };

    private static VehicleCategory ToVehicleCategory(RequestedVehicleCategory category) =>
        category switch
        {
            RequestedVehicleCategory.PetrolOrDiesel => VehicleCategory.PetrolOrDiesel,
            RequestedVehicleCategory.PlugInHybrid => VehicleCategory.PlugInHybrid,
            RequestedVehicleCategory.ElectricOrHydrogen => VehicleCategory.ElectricOrHydrogen,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, null)
        };
}
