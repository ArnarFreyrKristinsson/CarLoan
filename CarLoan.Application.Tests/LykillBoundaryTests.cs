using CarLoan.Application.Requests;
using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LykillBoundaryTests
{
    private const RequestedCarCondition New = RequestedCarCondition.New;
    private const RequestedCarCondition Used = RequestedCarCondition.Used;

    private readonly IMultiLenderLoanApplicationService _service = Engines.Lykill();

    private static LoanRequest Request(
        decimal purchasePrice, decimal downPayment, int months, RequestedCarCondition condition = New, int carAge = 0) =>
        new(purchasePrice, downPayment, months, condition, RequestedVehicleCategory.PetrolOrDiesel, carAge);

    public static TheoryData<string, LoanRequest, LoanRuleCode[]> Boundaries => new()
    {
        { "A1 at limit", Request(1_000_000m, 250_000m, 60), [] },
        { "A1 past limit", Request(1_000_000m, 250_000.01m, 60), [LoanRuleCode.MinimumLoanAmount] },

        { "A2 at limit", Request(1_500_000m, 150_000m, 60), [] },
        { "A2 past limit", Request(1_500_000m, 149_999.99m, 60), [LoanRuleCode.MinimumDownPayment, LoanRuleCode.MaximumLoanRatio] },

        { "A3 at limit", Request(40_000_000m, 10_000_000m, 60), [] },
        { "A3 past limit", Request(40_000_000m, 9_999_999.99m, 60), [LoanRuleCode.MaximumLoanAmount] },

        { "T1 ratio at limit", Request(4_000_000m, 400_000m, 60), [] },
        { "T1 ratio past limit", Request(4_000_000m, 399_999.99m, 60), [LoanRuleCode.MaximumLoanRatio] },
        { "T1 term at limit", Request(2_000_000m, 1_000_000m, 84), [] },
        { "T1 term past limit", Request(2_000_000m, 1_000_000m, 85), [LoanRuleCode.MaximumLoanPeriod] },

        { "T2 term at limit", Request(2_000_000m, 400_000m, 84, Used), [] },
        { "T2 term past limit", Request(2_000_000m, 400_000m, 85, Used), [LoanRuleCode.MaximumLoanPeriod] },

        { "T3 term at limit", Request(2_000_000m, 300_000m, 72, Used), [] },
        { "T3 term past limit", Request(2_000_000m, 300_000m, 73, Used), [LoanRuleCode.MaximumLoanPeriod] },
        { "T3 threshold past", Request(2_000_000m, 399_999.99m, 84, Used), [LoanRuleCode.MaximumLoanPeriod] },
        { "T3 ratio at limit", Request(4_000_000m, 400_000m, 60, Used), [] },
        { "T3 ratio past limit", Request(4_000_000m, 399_999.99m, 60, Used), [LoanRuleCode.MaximumLoanRatio] },

        { "T4 at limit", Request(1_000_000m, 250_000m, 6), [] },
        { "T4 past limit", Request(1_000_000m, 250_000m, 5), [LoanRuleCode.MinimumLoanPeriod] },

        { "C1 at limit", Request(2_000_000m, 300_000m, 60, Used, 7), [] },
        { "C1 past limit", Request(2_000_000m, 300_000m, 61, Used, 7), [LoanRuleCode.CarAge] },

        { "C2 at limit", Request(2_000_000m, 400_000m, 60, Used, 15), [] },
        { "C2 past limit", Request(2_000_000m, 400_000m, 61, Used, 15), [LoanRuleCode.CarAge] },
        { "C1/C2 threshold past", Request(2_000_000m, 399_999.99m, 60, Used, 15), [LoanRuleCode.CarAge] }
    };

    [Theory]
    [MemberData(nameof(Boundaries))]
    public void EvaluateLoanRequest_FailsExactlyTheExpectedRules_WhenLoanSitsOnLykillBoundary(
        string boundary, LoanRequest request, LoanRuleCode[] expectedFailures)
    {
        _service.EvaluateLoanRequest(request).Lykill().FailedCodes().Should().BeEquivalentTo(expectedFailures, boundary);
    }
}
