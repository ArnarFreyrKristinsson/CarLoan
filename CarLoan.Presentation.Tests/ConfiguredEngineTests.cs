using CarLoan.Application;
using CarLoan.Application.Requests;
using FluentAssertions;

namespace CarLoan.Presentation.Tests;

// The calculator is for one lender, and ResultView reads the engine's answer as one lender result.
// A second lender profile needs a story first; until then this fails before the page would.
public class ConfiguredEngineTests
{
    [Fact]
    public void EvaluateLoanRequest_AnswersForExactlyOneLender_WhenEngineConfiguredAsCalculatorRunsIt()
    {
        var request = new LoanRequest(5_000_000m, 1_000_000m, 60, RequestedCarCondition.New, RequestedVehicleCategory.ElectricOrHydrogen, null);

        var outcome = Engines.Lykill().EvaluateLoanRequest(request);

        outcome.Should().BeOfType<LoanEvaluationOutcome.Evaluated>().Which.Lenders.Should().ContainSingle();
    }
}
