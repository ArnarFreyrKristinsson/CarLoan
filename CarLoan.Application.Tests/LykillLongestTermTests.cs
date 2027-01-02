using CarLoan.Application.Requests;
using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LykillLongestTermTests
{
    private const int MinimumTerm = 6;

    private readonly IMultiLenderLoanApplicationService _service = Engines.Lykill();

    public static TheoryData<RequestedCarCondition, decimal, int> Cars
    {
        get
        {
            var cars = new TheoryData<RequestedCarCondition, decimal, int>();

            foreach (decimal downPayment in new[] { 1_000_000m, 750_000m, 250_000m })
            {
                cars.Add(RequestedCarCondition.New, downPayment, 0);

                foreach (int age in new[] { 0, 2, 5, 6, 8, 11, 12, 13, 14, 19, 20, 25 })
                    cars.Add(RequestedCarCondition.Used, downPayment, age);
            }

            return cars;
        }
    }

    private IEnumerable<LoanRuleCode> TermRuleFailures(LoanRequest request) =>
        _service.EvaluateLoanRequest(request).Lykill().FailedCodes()
            .Where(code => code is LoanRuleCode.MaximumLoanPeriod or LoanRuleCode.CarAge);

    private int? LongestTerm(LoanRequest request) =>
        _service.EvaluateLoanRequest(request).Lykill().MaximumLoanPeriodInMonths;

    [Theory]
    [MemberData(nameof(Cars))]
    public void EvaluateLoanRequest_ReportsLongestTermWhereTermRulesStartFailing_WhenTheTermIsAllowed(
        RequestedCarCondition condition, decimal downPayment, int carAge)
    {
        var request = new LoanRequest(5_000_000m, downPayment, 60, condition, RequestedVehicleCategory.ElectricOrHydrogen, carAge);
        int longest = LongestTerm(request) ?? throw new InvalidOperationException("Lykill's term rules always limit the term.");

        if (longest < MinimumTerm)
        {
            TermRuleFailures(request with { LoanPeriodInMonths = MinimumTerm }).Should().Contain(LoanRuleCode.CarAge);
            return;
        }

        TermRuleFailures(request with { LoanPeriodInMonths = longest }).Should().BeEmpty();
        TermRuleFailures(request with { LoanPeriodInMonths = longest + 1 }).Should().NotBeEmpty();
    }
}
