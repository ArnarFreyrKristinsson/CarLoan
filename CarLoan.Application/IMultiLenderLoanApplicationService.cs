using CarLoan.Application.Requests;

namespace CarLoan.Application;

public interface IMultiLenderLoanApplicationService
{
    LoanEvaluationOutcome EvaluateLoanRequest(LoanRequest request);

    LoanFigures? CalculateLoanFigures(decimal purchasePrice, decimal downPayment);

    LenderLimits GetLenderLimits();

    bool IsValidPurchasePrice(decimal purchasePrice);

    bool OffersFeeDiscount(RequestedVehicleCategory vehicleCategory);
}
