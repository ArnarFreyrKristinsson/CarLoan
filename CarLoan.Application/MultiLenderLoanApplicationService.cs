using CarLoan.Application.Mapping;
using CarLoan.Application.Requests;
using CarLoan.Domain.Lenders;
using CarLoan.Domain.Models;
using CarLoan.Domain.Pricing;
using CarLoan.Domain.Validators;

namespace CarLoan.Application;

public sealed class MultiLenderLoanApplicationService(
    ILoanPricer loanPricer,
    IReadOnlyDictionary<string, LenderProfile> lenderProfiles) : IMultiLenderLoanApplicationService
{
    private readonly ILoanPricer _loanPricer = loanPricer ?? throw new ArgumentNullException(nameof(loanPricer));
    private readonly Dictionary<string, LenderProfile> _lenderProfiles = SnapshotProfiles(lenderProfiles);

    public LoanEvaluationOutcome EvaluateLoanRequest(LoanRequest request)
    {
        var inputErrors = LoanRequestValidator.Validate(request);

        if (inputErrors.Count > 0)
            return new LoanEvaluationOutcome.InvalidRequest(inputErrors);

        var loan = LoanRequestMapper.ToLoan(request);

        return new LoanEvaluationOutcome.Evaluated(
            [.. _lenderProfiles.Values.Select(profile => EvaluateForLender(profile, loan))],
            LoanFigures.From(loan.Terms));
    }

    // A down payment of the whole price is an input error in a request, which needs something left
    // to finance, but its figures exist: nothing financed, the whole price paid down. No figure
    // depends on the term, so any well-formed one will do.
    public LoanFigures? CalculateLoanFigures(decimal purchasePrice, decimal downPayment) =>
        IsValidPurchasePrice(purchasePrice) && downPayment >= 0 && downPayment <= purchasePrice
            ? LoanFigures.From(new LoanTerms(purchasePrice, downPayment, LoanRequestValidator.ShortestWellFormedLoanPeriodInMonths))
            : null;

    // A lender without a limit lends across the whole range a request may have, so a limit that
    // leaves it out would cut off loans it makes. A loan needs something left to finance, so a
    // lender without a loan minimum still needs the smallest whole loan on top of its down payment.
    public LenderLimits GetLenderLimits()
    {
        var bounds = _lenderProfiles.Values.Select(profile => profile.Bounds).DefaultIfEmpty(LenderBounds.None).ToList();

        return new(
            bounds.Min(bound => (bound.MinimumLoanAmount ?? LoanRequestValidator.SmallestWholeAmount) + bound.MinimumDownPayment),
            bounds.Min(bound => bound.MinimumDownPayment),
            bounds.Min(bound => bound.MinimumLoanPeriodInMonths ?? LoanRequestValidator.ShortestWellFormedLoanPeriodInMonths),
            bounds.Max(bound => bound.MaximumLoanPeriodInMonths ?? LoanRequestValidator.MaximumLoanPeriodInMonths));
    }

    public bool IsValidPurchasePrice(decimal purchasePrice) => LoanRequestValidator.IsValidPurchasePrice(purchasePrice);

    // An unsupported category is an input error in a request, not a programming error, so it is
    // answered rather than thrown for: no schedule discounts it.
    public bool OffersFeeDiscount(RequestedVehicleCategory vehicleCategory)
    {
        if (!Enum.IsDefined(vehicleCategory))
            return false;

        var category = LoanRequestMapper.ToVehicleCategory(vehicleCategory);

        return _lenderProfiles.Values.Any(profile => profile.FeeCalculator.OffersDiscountFor(category));
    }

    private static Dictionary<string, LenderProfile> SnapshotProfiles(IReadOnlyDictionary<string, LenderProfile> lenderProfiles)
    {
        ArgumentNullException.ThrowIfNull(lenderProfiles);

        if (lenderProfiles.Values.Any(profile => profile is null))
            throw new ArgumentException("Profile in lender profiles must not be null.", nameof(lenderProfiles));

        return new Dictionary<string, LenderProfile>(lenderProfiles);
    }

    // The rules run against the pre-fee loan amount, which no price changes, so validation and
    // pricing are independent.
    private LenderLoanEvaluationResult EvaluateForLender(LenderProfile profile, Loan loan)
    {
        var price = _loanPricer.Price(profile, loan);

        return new LenderLoanEvaluationResult(
            profile.Name,
            profile.Validator.Validate(loan),
            price.MonthlyPayment,
            price.InterestRate,
            price.OriginationFee,
            price.RegistrationFee,
            price.PaymentFee,
            price.Principal,
            price.TotalInterest,
            price.PricingGaps,
            profile.MaximumLoanPeriodInMonths(loan));
    }
}
