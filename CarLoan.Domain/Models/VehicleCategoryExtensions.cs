namespace CarLoan.Domain.Models;

public static class VehicleCategoryExtensions
{
    /// <summary>
    /// Settles which vehicles count as green, so the interest rate and the fee discount always agree on it.
    /// </summary>
    // A plug-in hybrid is not green.
    public static bool IsGreen(this VehicleCategory category) => category == VehicleCategory.ElectricOrHydrogen;
}
