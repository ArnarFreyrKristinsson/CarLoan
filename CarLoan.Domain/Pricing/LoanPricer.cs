using CarLoan.Domain.Calculators;
using CarLoan.Domain.Guards;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;

namespace CarLoan.Domain.Pricing;

public sealed class LoanPricer(ILoanCalculator calculator) : ILoanPricer
{
    private readonly ILoanCalculator _calculator = Guard.NotNull(calculator, nameof(calculator));

    // A price exists only where the lender's schedule has one: the principal needs the fee, and the
    // payment needs the principal and the rate. The gaps say which is missing.
    public LoanPrice Price(LenderProfile lender, Loan loan)
    {
        ArgumentNullException.ThrowIfNull(lender);
        // Stryker disable once Statement: equivalent, because the only public-API caller, MultiLenderLoanApplicationService, always passes a freshly built Loan from LoanRequestMapper.ToLoan, so loan is never null here, and a direct null still meets the rate provider's own ArgumentNullException for loan.
        ArgumentNullException.ThrowIfNull(loan);

        decimal? interestRate = lender.RateProvider.GetInterestRate(loan);
        var fee = lender.FeeCalculator.Calculate(loan);
        IReadOnlyList<PricingGap> pricingGaps =
            [.. new[] { lender.RateProvider.FindPricingGap(loan), lender.FeeCalculator.FindPricingGap(loan) }.OfType<PricingGap>()];

        decimal? principal = fee is null ? null : loan.Terms.LoanAmount + fee.Amount + lender.RegistrationFee;
        var annuity = principal is decimal financed && interestRate is decimal rate
            ? new AnnuityTerms(financed, rate, loan.Terms.LoanPeriodInMonths)
            : null;

        return new LoanPrice(
            interestRate,
            fee,
            lender.RegistrationFee,
            lender.PaymentFee,
            principal,
            annuity is null ? null : _calculator.CalculateAnnuityPayment(annuity) + lender.PaymentFee,
            annuity is null ? null : _calculator.CalculateTotalInterest(annuity),
            pricingGaps);
    }
}
