using CarLoan.Application.Mapping;
using CarLoan.Application.Requests;
using CarLoan.Domain.Calculators;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;
using CarLoan.Domain.Validators;

namespace CarLoan.Application;

public class MultiLenderLoanApplicationService(
    ILoanCalculator loanCalculator,
    IReadOnlyDictionary<string, LenderProfile> lenderProfiles) : IMultiLenderLoanApplicationService
{
    private readonly ILoanCalculator _loanCalculator = loanCalculator ?? throw new ArgumentNullException(nameof(loanCalculator));
    private readonly IReadOnlyDictionary<string, LenderProfile> _lenderProfiles = SnapshotProfiles(lenderProfiles);

    public LoanEvaluationOutcome EvaluateLoanRequest(LoanRequest request)
    {
        var inputErrors = LoanRequestValidator.Validate(request);

        if (inputErrors.Count > 0)
            return new LoanEvaluationOutcome.InvalidRequest(inputErrors);

        var loan = LoanRequestMapper.ToLoan(request);

        return new LoanEvaluationOutcome.Evaluated(EvaluateLoan(loan), LoanFigures.From(loan.Terms));
    }

    /// <summary>
    /// Only the price and the down payment decide the figures, so the term and the rate are
    /// placeholders the figures never read.
    /// </summary>
    public LoanFigures? CalculateLoanFigures(decimal purchasePrice, decimal downPayment) =>
        LoanRequestValidator.ValidateAmounts(purchasePrice, downPayment)
            .All(error => PaysWholePrice(error, purchasePrice, downPayment))
            ? LoanFigures.From(new LoanTerms(purchasePrice, downPayment, LoanPeriodInMonths: 0, InterestRate: 0m))
            : null;

    /// <summary>
    /// The slider starts at the lowest down payment any lender accepts, and ends at 97% of the price
    /// rounded down to a whole step (US-6 AC6). It has no top end when there is no well-formed price,
    /// or when that end would not be above the start.
    /// </summary>
    public DownPaymentSliderEnds CalculateDownPaymentSliderEnds(decimal? purchasePrice)
    {
        decimal minimum = _lenderProfiles.Values
            .SelectMany(profile => profile.Rules.OfType<IDownPaymentMinimum>())
            .Select(rule => rule.MinimumDownPayment)
            .DefaultIfEmpty(0m)
            .Min();

        decimal? maximum = purchasePrice is decimal price && LoanRequestValidator.ValidatePurchasePrice(price) is null
            ? Math.Floor(price * DownPaymentSliderEnds.ShareOfPrice / DownPaymentSliderEnds.Step) * DownPaymentSliderEnds.Step
            : null;

        return new(minimum, maximum > minimum ? maximum : null);
    }

    /// <summary>
    /// A request needs something left to finance, so a down payment of the whole price is an input
    /// error there. Its figures still exist: nothing financed, the whole price paid down.
    /// </summary>
    private static bool PaysWholePrice(InputError error, decimal purchasePrice, decimal downPayment) =>
        error.Kind == InputErrorKind.MustBeLessThanPurchasePrice && downPayment == purchasePrice;

    private static Dictionary<string, LenderProfile> SnapshotProfiles(
        IReadOnlyDictionary<string, LenderProfile> lenderProfiles)
    {
        ArgumentNullException.ThrowIfNull(lenderProfiles);

        if (lenderProfiles.Values.Any(profile => profile is null))
        {
            throw new ArgumentException("Profile in lender profiles must not be null.", nameof(lenderProfiles));
        }

        return new Dictionary<string, LenderProfile>(lenderProfiles);
    }

    private IReadOnlyList<LenderLoanEvaluationResult> EvaluateLoan(Loan loan) =>

        [.. _lenderProfiles.Values.Select(profile => EvaluateForLender(profile, loan))];

    /// <summary>
    /// Prices the loan wherever the lender's schedule has a price for it, and validates it. The
    /// rules run against the pre-fee loan amount, which no price changes. A payment needs both
    /// the rate and the fee, so a missing one leaves it out, and the gaps say why. The monthly
    /// payment adds the lender's payment fee to the annuity (P6); total interest counts the
    /// annuity alone (P5).
    /// </summary>
    private LenderLoanEvaluationResult EvaluateForLender(LenderProfile profile, Loan loan)
    {
        decimal? interestRate = profile.RateProvider.GetInterestRate(loan);
        var fee = profile.FeeCalculator.Calculate(loan);
        IReadOnlyList<PricingGap> pricingGaps =
            [.. new[] { profile.RateProvider.FindPricingGap(loan), profile.FeeCalculator.FindPricingGap(loan) }.OfType<PricingGap>()];

        var principalTerms = fee is null
            ? null
            : loan.Terms with { OriginationFee = fee.Amount, RegistrationFee = profile.RegistrationFee };
        var pricedTerms = interestRate is decimal rate && principalTerms is not null
            ? principalTerms with { InterestRate = rate }
            : null;

        return new LenderLoanEvaluationResult(
            profile.Name,
            new LoanValidator(profile.Rules).Validate(loan),
            pricedTerms is null ? null : _loanCalculator.CalculateAnnuityPayment(pricedTerms) + profile.PaymentFee,
            interestRate,
            fee,
            profile.RegistrationFee,
            profile.PaymentFee,
            principalTerms?.Principal,
            pricedTerms is null ? null : _loanCalculator.CalculateTotalInterest(pricedTerms),
            pricingGaps,
            MaximumLoanPeriodInMonths(profile, loan));
    }

    /// <summary>
    /// The tightest limit among the lender's rules that cap the term; null when none does.
    /// </summary>
    private static int? MaximumLoanPeriodInMonths(LenderProfile profile, Loan loan) =>
        profile.Rules.OfType<ILoanPeriodCap>().Min(cap => cap.MaximumLoanPeriodInMonths(loan));
}