using CarLoan.Domain.Calculators;
using CarLoan.Domain.Pricing;

namespace CarLoan.Application;

public static class LoanEngine
{
    public static IMultiLenderLoanApplicationService Create() =>
        new MultiLenderLoanApplicationService(new LoanPricer(new LoanCalculator()), LenderProfiles.Build());
}
