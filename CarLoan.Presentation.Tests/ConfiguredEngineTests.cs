using CarLoan.Application;
using CarLoan.Application.Requests;
using FluentAssertions;

namespace CarLoan.Presentation.Tests;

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
