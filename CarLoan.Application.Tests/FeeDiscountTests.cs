using CarLoan.Application.Requests;

namespace CarLoan.Application.Tests;

/// <summary>
/// Whether any lender's origination fee schedule discounts a vehicle category (lykill.md F1–F3),
/// asked before there is a request (US-2 AC2–AC3).
/// </summary>
public class FeeDiscountTests
{
    private static readonly IMultiLenderLoanApplicationService _lykill = Engines.Lykill();

    [Theory]
    [InlineData(RequestedVehicleCategory.PetrolOrDiesel, false)]
    [InlineData(RequestedVehicleCategory.PlugInHybrid, true)]
    [InlineData(RequestedVehicleCategory.ElectricOrHydrogen, true)]
    public void OffersFeeDiscount_ReportsLykillsDiscounts_WhenLykillIsTheLender(RequestedVehicleCategory category, bool expected)
    {
        // F1 for V3, F2 for V2, nothing for V1.
        Assert.Equal(expected, _lykill.OffersFeeDiscount(category));
    }

    [Theory]
    [InlineData(RequestedVehicleCategory.PetrolOrDiesel)]
    [InlineData(RequestedVehicleCategory.PlugInHybrid)]
    [InlineData(RequestedVehicleCategory.ElectricOrHydrogen)]
    public void OffersFeeDiscount_ReturnsFalse_WhenLenderSetsNoDiscounts(RequestedVehicleCategory category)
    {
        var service = Engines.With(Engines.Lender("A", greenFeeDiscountPercentage: 0m, plugInHybridRateDiscount: 0m));

        Assert.False(service.OffersFeeDiscount(category));
    }

    [Theory]
    [InlineData(RequestedVehicleCategory.PlugInHybrid)]
    [InlineData(RequestedVehicleCategory.ElectricOrHydrogen)]
    public void OffersFeeDiscount_ReturnsTrue_WhenOnlySomeLendersOfferDiscount(RequestedVehicleCategory category)
    {
        var service = Engines.With(
            Engines.Lender("A", greenFeeDiscountPercentage: 0m, plugInHybridRateDiscount: 0m),
            Engines.Lender("B"));

        Assert.True(service.OffersFeeDiscount(category));
    }

    [Theory]
    [InlineData(RequestedVehicleCategory.PetrolOrDiesel)]
    [InlineData(RequestedVehicleCategory.PlugInHybrid)]
    [InlineData(RequestedVehicleCategory.ElectricOrHydrogen)]
    public void OffersFeeDiscount_ReturnsFalse_WhenThereAreNoLenders(RequestedVehicleCategory category)
    {
        Assert.False(Engines.With().OffersFeeDiscount(category));
    }

    [Fact]
    public void OffersFeeDiscount_ReturnsFalse_WhenVehicleCategoryIsUnsupported()
    {
        // An unsupported category is an input error in a request, not a programming error, so it does not throw.
        Assert.False(_lykill.OffersFeeDiscount((RequestedVehicleCategory)99));
    }
}
