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

    /// <summary>
    /// The ends of the screen's down payment slider for a purchase price, or for none yet: from the
    /// lowest down payment any lender accepts to 97% of the price, rounded down to a whole step.
    /// </summary>
    DownPaymentSliderEnds CalculateDownPaymentSliderEnds(decimal? purchasePrice);
}
