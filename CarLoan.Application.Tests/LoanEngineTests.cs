using CarLoan.Application.Requests;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LoanEngineTests
{
    [Fact]
    public void Create_PricesReferenceExampleToItsMonthlyPayment_WhenLenderSettingsAreEmbedded()
    {
        // lykill.md §7: a used electric car, 5,000,000 with 1,000,000 down, 84 months. Annuity
        // 69,504.43 plus the 120 payment fee (P6).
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
