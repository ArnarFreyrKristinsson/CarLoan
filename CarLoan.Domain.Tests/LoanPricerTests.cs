using CarLoan.Domain.Calculators;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;
using CarLoan.Domain.Pricing;
using CarLoan.Domain.Providers;
using FluentAssertions;

namespace CarLoan.Domain.Tests;

public class LoanPricerTests
{
    private static readonly LenderProfile _lender = new(
        "Lender",
        [],
        new LoanInterestRateProvider(new RateTable([new RateTier(90m, 10.00m)]), new RateTable([new RateTier(90m, 9.30m)])),
        new OriginationFeeCalculator(new OriginationFeeSettings([new FeeTier(84, 3.20m)], 18_000m, 50m, 1.00m, 6)),
        2_500m,
        300m);

    private readonly LoanPricer _pricer = new(new LoanCalculator());

    [Fact]
    public void Price_AddsOriginationAndRegistrationFeeToLoanAmount_WhenScheduleHasFee()
    {
        var price = _pricer.Price(_lender, Loans.Create());

        price.OriginationFee!.Amount.Should().Be(32_000m);
        price.RegistrationFee.Should().Be(2_500m);
        price.Principal.Should().Be(1_034_500m);
    }

    [Fact]
    public void Price_AddsPaymentFeeToAnnuity_WhenScheduleHasRateAndFee()
    {
        var price = _pricer.Price(_lender, Loans.Create());

        price.InterestRate.Should().Be(10.00m);
        price.PaymentFee.Should().Be(300m);
        price.MonthlyPayment.Should().Be(17_473.92m);
        price.PricingGaps.Should().BeEmpty();
    }

    [Fact]
    public void Price_LeavesPaymentFeeOutOfTotalInterest_WhenLenderChargesOne()
    {
        _pricer.Price(_lender, Loans.Create()).TotalInterest.Should().Be(408_109.28m);
    }

    [Fact]
    public void Price_ReportsPrincipalButNoPayment_WhenScheduleHasNoRateForRatio()
    {
        var price = _pricer.Price(_lender, Loans.Create(downPayment: 100_000m));

        price.InterestRate.Should().BeNull();
        price.Principal.Should().Be(1_963_300m);
        price.MonthlyPayment.Should().BeNull();
        price.TotalInterest.Should().BeNull();
        price.PricingGaps.Should().Equal(new PricingGap(PricingGapCode.InterestRate, 0m, 90m));
    }
}
