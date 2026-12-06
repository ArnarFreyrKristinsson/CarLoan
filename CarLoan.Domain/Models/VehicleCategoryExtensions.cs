namespace CarLoan.Domain.Models;

public static class VehicleCategoryExtensions
{
    // lykill.md, Green: electric or hydrogen only; a plug-in hybrid is not green.
    public static bool IsGreen(this VehicleCategory category) => category == VehicleCategory.ElectricOrHydrogen;
}
