namespace CarLoan.Domain.Models;

public static class VehicleCategoryExtensions
{
    // A plug-in hybrid is not green.
    public static bool IsGreen(this VehicleCategory category) => category == VehicleCategory.ElectricOrHydrogen;
}
