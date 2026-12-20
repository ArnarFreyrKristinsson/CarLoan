using CarLoan.Application.Requests;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LoanEngineTests
{
    [Fact]
    public void Create_PricesReferenceExampleToItsMonthlyPayment_WhenLenderSettingsAreEmbedded()
    {
        var request = new LoanRequest(5_000_000m, 1_000_000m, 84, RequestedCarCondition.Used, RequestedVehicleCategory.ElectricOrHydrogen, 5);

        LoanEngine.Create().EvaluateLoanRequest(request).Lykill().MonthlyPayment.Should().Be(69_624.43m);
    }

    [Fact]
    public void Create_EvaluatesEveryConfiguredLender_WhenLenderSettingsAreEmbedded()
    {
        var outcome = LoanEngine.Create().EvaluateLoanRequest(Requests.Create());

        outcome.Evaluated().Lenders.Select(lender => lender.LenderName).Should().BeEquivalentTo(["Lykill"]);
    }
}
