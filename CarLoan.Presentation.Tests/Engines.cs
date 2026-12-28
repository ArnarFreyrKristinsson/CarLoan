using CarLoan.Application;

namespace CarLoan.Presentation.Tests;

internal static class Engines
{
    public static IMultiLenderLoanApplicationService Lykill() => LoanEngine.Create();
}
