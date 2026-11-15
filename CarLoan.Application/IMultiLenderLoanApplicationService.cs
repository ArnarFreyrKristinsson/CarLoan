using CarLoan.Application.Requests;

namespace CarLoan.Application;

public interface IMultiLenderLoanApplicationService
{
    LoanEvaluationOutcome EvaluateLoanRequest(LoanRequest request);

    /// <summary>
    /// The figures that the price and down payment decide alone, for a screen that cannot send a
    /// whole request yet. Null when either amount would be an input error in a request, except a
    /// down payment equal to the price, which gives nothing financed and 100% down.
    /// </summary>
    LoanFigures? CalculateLoanFigures(decimal purchasePrice, decimal downPayment);
}
