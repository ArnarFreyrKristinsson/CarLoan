using CarLoan.Application.Requests;
using CarLoan.Domain.Models;

namespace CarLoan.Application.Mapping;

internal static class LoanRequestMapper
{
    /// <summary>
    /// Turns what the buyer entered into the loan that lenders' rules and prices work on, keeping the
    /// screen's input apart from the engine's own model.
    /// </summary>
    public static Loan ToLoan(LoanRequest request) =>
        new(
            new LoanTerms(request.PurchasePrice, request.DownPayment, request.LoanPeriodInMonths),
            new Car(
                ToCarCondition(request.CarCondition),
                ToVehicleCategory(request.VehicleCategory),
                ToCarAge(request)));

    /// <summary>
    /// Takes the age only from used cars, so an age left over from an earlier choice never affects a new
    /// car.
    /// </summary>
    private static int ToCarAge(LoanRequest request) =>
        request.CarCondition == RequestedCarCondition.Used
            ? request.CarAgeInYears ?? throw new ArgumentOutOfRangeException(nameof(request), request.CarAgeInYears, null)
            : 0;

    /// <summary>
    /// Carries the buyer's choice of new or used into the engine, where it decides which term and age
    /// limits apply.
    /// </summary>
    private static CarCondition ToCarCondition(RequestedCarCondition condition) =>
        condition switch
        {
            RequestedCarCondition.New => CarCondition.New,
            RequestedCarCondition.Used => CarCondition.Used,
            _ => throw new ArgumentOutOfRangeException(nameof(condition), condition, null)
        };

    /// <summary>
    /// Carries the buyer's choice of vehicle type into the engine, where it decides the interest rate and
    /// any fee discount.
    /// </summary>
    public static VehicleCategory ToVehicleCategory(RequestedVehicleCategory category) =>
        category switch
        {
            RequestedVehicleCategory.PetrolOrDiesel => VehicleCategory.PetrolOrDiesel,
            RequestedVehicleCategory.PlugInHybrid => VehicleCategory.PlugInHybrid,
            RequestedVehicleCategory.ElectricOrHydrogen => VehicleCategory.ElectricOrHydrogen,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, null)
        };
}
