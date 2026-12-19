using CarLoan.Application.Requests;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;

namespace CarLoan.Application.Tests;

public class FeeDiscountTests
{
    private static readonly IMultiLenderLoanApplicationService _lykill = Engines.Lykill();

    [Theory]
    [InlineData(RequestedVehicleCategory.PetrolOrDiesel, false)]
    [InlineData(RequestedVehicleCategory.PlugInHybrid, true)]
    [InlineData(RequestedVehicleCategory.ElectricOrHydrogen, true)]
    public void OffersFeeDiscount_ReportsLykillsDiscounts_WhenLykillIsTheLender(RequestedVehicleCategory category, bool expected)
    {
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

    [Fact]
    public void OffersFeeDiscount_ReturnsTrue_WhenDiscountLowersOnlySomeFeeTiers()
    {
        var template = Engines.Lender("A");
        var lender = new LenderProfile(
            "A",
            template.Rules,
            template.RateProvider,
            new OriginationFeeCalculator(new OriginationFeeSettings(
                [new FeeTier(12, 0.5m), new FeeTier(84, 10m)],
                18_000m,
                0m,
                // Rounds away on the 10% tier, so only the 0.5% tier is discounted.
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
        Assert.False(_lykill.OffersFeeDiscount((RequestedVehicleCategory)99));
    }
}
