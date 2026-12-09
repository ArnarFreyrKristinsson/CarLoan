using CarLoan.Application;

namespace CarLoan.Presentation.Tests;

// The engine CarLoan.Web runs, from the engine's one composition point.
internal static class Engines
{
    public static IMultiLenderLoanApplicationService Lykill() => LoanEngine.Create();
}
