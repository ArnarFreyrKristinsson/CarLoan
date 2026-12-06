using CarLoan.Domain.Calculators;
using CarLoan.Domain.Pricing;

namespace CarLoan.Application;

// The one place the engine is composed, so the app and its tests run the same engine.
public static class LoanEngine
{
    public static IMultiLenderLoanApplicationService Create() =>
        new MultiLenderLoanApplicationService(new LoanPricer(new LoanCalculator()), LenderProfiles.Build());
}
