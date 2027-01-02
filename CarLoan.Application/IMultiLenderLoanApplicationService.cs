using CarLoan.Application.Requests;

namespace CarLoan.Application;

public interface IMultiLenderLoanApplicationService
{
    /// <summary>
    /// Answers the calculator's main question: what the loan costs at each lender, and whether they would
    /// grant it. Input that makes no sense is reported separately from a refusal.
    /// </summary>
    LoanEvaluationOutcome EvaluateLoanRequest(LoanRequest request);

    /// <summary>
    /// Gives the figures that depend only on the price and down payment, so the down payment percentage
    /// stays on screen while the rest of the form is incomplete.
    /// </summary>
    LoanFigures? CalculateLoanFigures(decimal purchasePrice, decimal downPayment);

    /// <summary>
    /// Gives the widest limits across all lenders, so the calculator's sliders are not held back by the
    /// strictest one.
    /// </summary>
    LenderLimits GetLenderLimits();

    /// <summary>
    /// Tells whether a price is one the engine accepts, so a screen can hold back what depends on the price
    /// without keeping its own copy of the limits.
    /// </summary>
    bool IsValidPurchasePrice(decimal purchasePrice);

    /// <summary>
    /// Tells whether any lender gives a type of vehicle a cheaper origination fee, so the amount saved is
    /// shown only where there can be one.
    /// </summary>
    bool OffersFeeDiscount(RequestedVehicleCategory vehicleCategory);
}
