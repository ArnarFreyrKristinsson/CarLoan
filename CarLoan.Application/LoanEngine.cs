using CarLoan.Domain.Calculators;
using CarLoan.Domain.Pricing;

namespace CarLoan.Application;

public static class LoanEngine
{
    /// <summary>
    /// Gives the calculator a ready-to-use engine, so the app and the tests run on the same lenders and the
    /// same pricing.
    /// </summary>
    public static IMultiLenderLoanApplicationService Create() =>
        new MultiLenderLoanApplicationService(new LoanPricer(new LoanCalculator()), LenderProfiles.Build());
}
