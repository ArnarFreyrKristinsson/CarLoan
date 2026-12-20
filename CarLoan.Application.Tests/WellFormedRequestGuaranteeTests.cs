using CarLoan.Application.Requests;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class WellFormedRequestGuaranteeTests
{
    private readonly IMultiLenderLoanApplicationService _service = Engines.Lykill();

    public static TheoryData<LoanRequest> ExtremeWellFormedRequests
    {
        get
        {
            var requests = new TheoryData<LoanRequest>();

            foreach (var category in Enum.GetValues<RequestedVehicleCategory>())
            {
                foreach (var condition in Enum.GetValues<RequestedCarCondition>())
                {
                    requests.Add(new(1_000_000_000_000m, 0m, 1_200, condition, category, int.MaxValue));
                    requests.Add(new(1_000_000_000_000m, 999_999_999_999.99m, 1, condition, category, 0));
                    requests.Add(new(0.01m, 0m, 1, condition, category, 0));
                    requests.Add(new(0.01m, 0m, 1_200, condition, category, int.MaxValue));
                }

                requests.Add(new(1_000_000_000_000m, 0m, 1_200, RequestedCarCondition.New, category, int.MinValue));
            }

            return requests;
        }
    }

    public static TheoryData<LoanRequest> PricedExtremeWellFormedRequests
    {
        get
        {
            var requests = new TheoryData<LoanRequest>();

            foreach (var category in Enum.GetValues<RequestedVehicleCategory>())
            {
                foreach (var condition in Enum.GetValues<RequestedCarCondition>())
                {
                    requests.Add(new(1_000_000_000_000m, 100_000_000_000m, 84, condition, category, 0));
                    requests.Add(new(0.02m, 0.01m, 6, condition, category, 0));
                }
            }

            return requests;
        }
    }

    [Theory]
    [MemberData(nameof(ExtremeWellFormedRequests))]
    [MemberData(nameof(PricedExtremeWellFormedRequests))]
    public void EvaluateLoanRequest_EvaluatesWithoutNegativeAmounts_WhenRequestHasNoInputErrors(LoanRequest request)
    {
        LoanRequestValidator.Validate(request).Should().BeEmpty();

        var evaluated = _service.EvaluateLoanRequest(request).Evaluated();

        Amounts(evaluated).Where(amount => amount is not null)
            .Should().AllSatisfy(amount => amount.Should().BeGreaterThanOrEqualTo(0m));
    }

    [Theory]
    [MemberData(nameof(PricedExtremeWellFormedRequests))]
    public void EvaluateLoanRequest_ReportsEveryAmount_WhenSchedulesPriceTheExtreme(LoanRequest request)
    {
        var evaluated = _service.EvaluateLoanRequest(request).Evaluated();

        evaluated.Lenders.Should().AllSatisfy(lender => lender.PricingGaps.Should().BeEmpty());
        Amounts(evaluated).Should().NotContainNulls();
    }

    private static IEnumerable<decimal?> Amounts(LoanEvaluationOutcome.Evaluated evaluated) =>
    [
        evaluated.Loan.LoanAmount,
        evaluated.Loan.FinancingRatio,
        evaluated.Loan.DownPaymentShare,
        .. evaluated.Lenders.SelectMany(lender => new[]
        {
            lender.MonthlyPayment,
            lender.InterestRate,
            lender.OriginationFee?.Amount,
            lender.OriginationFee?.AmountSaved,
            lender.RegistrationFee,
            lender.PaymentFee,
            lender.Principal,
            lender.TotalInterest
        })
    ];
}
