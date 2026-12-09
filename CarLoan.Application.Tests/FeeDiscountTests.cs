using CarLoan.Application.Requests;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;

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

    [Fact]
    public void OffersFeeDiscount_ReturnsTrue_WhenDiscountLowersOnlySomeFeeTiers()
    {
        // Contract, OffersFeeDiscount: true when the lender's fee schedule has a discount for the
        // category (F2 for V2). One discounted band is enough. With a plug-in hybrid discount of
        // 0.0000000000000000000000000001 points:
        //   12-month band, 0.5%: 0.5 - 1e-28 = 0.4999999999999999999999999999 (fits a decimal), below 0.5;
        //   84-month band, 10%: 10 - 1e-28 needs 29 significant digits and rounds back to 10, so no discount.
        var template = Engines.Lender("A");
        var lender = new LenderProfile(
            "A",
            template.Rules,
            template.RateProvider,
            new OriginationFeeCalculator(new OriginationFeeSettings(
                [new FeeTier(12, 0.5m), new FeeTier(84, 10m)],
                18_000m,
                0m,
                0.0000000000000000000000000001m,
                6)),
            template.RegistrationFee,
            template.PaymentFee);

        Assert.True(Engines.With(lender).OffersFeeDiscount(RequestedVehicleCategory.PlugInHybrid));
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
