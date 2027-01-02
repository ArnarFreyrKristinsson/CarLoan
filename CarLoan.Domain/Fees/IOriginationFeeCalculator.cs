using CarLoan.Domain.Models;

namespace CarLoan.Domain.Fees;

public interface IOriginationFeeCalculator
{
    /// <summary>
    /// Works out the origination fee, which is added to the loan and raises the monthly payment.
    /// </summary>
    OriginationFee? Calculate(Loan loan);

    /// <summary>
    /// Reports the terms a lender has fees for when the loan falls outside them, so the buyer can be told
    /// why there is no payment to show.
    /// </summary>
    PricingGap? FindPricingGap(Loan loan);

    /// <summary>
    /// Tells whether a type of vehicle gets a cheaper fee, so the amount saved is only shown to buyers who
    /// can save something.
    /// </summary>
    bool OffersDiscountFor(VehicleCategory category);
}
