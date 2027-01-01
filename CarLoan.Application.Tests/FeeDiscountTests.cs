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
}
