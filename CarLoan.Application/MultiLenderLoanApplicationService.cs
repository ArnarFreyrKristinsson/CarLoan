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

    /// <summary>
    /// Gives the buyer every lender's answer to the same loan, or points out the input to correct before
    /// any lender is asked.
    /// </summary>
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

    /// <summary>
    /// Keeps the down payment percentage on screen while other fields, such as the car's age, are still
    /// empty or wrong.
    /// </summary>
    // The down payment may equal the price here: those figures exist, though a request refuses them.
    public LoanFigures? CalculateLoanFigures(decimal purchasePrice, decimal downPayment) =>
        IsValidPurchasePrice(purchasePrice) && downPayment >= 0 && downPayment <= purchasePrice
            ? LoanFigures.From(new LoanTerms(purchasePrice, downPayment, LoanRequestValidator.ShortestWellFormedLoanPeriodInMonths))
            : null;

    /// <summary>
    /// Gives the lender limits the calculator's sliders are built on, taken across all lenders so the
    /// strictest one does not narrow the choice.
    /// </summary>
    public LenderLimits GetLenderLimits()
    {
        var bounds = _lenderProfiles.Values.Select(profile => profile.Bounds).DefaultIfEmpty(LenderBounds.None).ToList();

        return new(
            bounds.Min(bound => (bound.MinimumLoanAmount ?? LoanRequestValidator.SmallestWholeAmount) + bound.MinimumDownPayment),
            bounds.Min(bound => bound.MinimumDownPayment),
            bounds.Min(bound => bound.MinimumLoanPeriodInMonths ?? LoanRequestValidator.ShortestWellFormedLoanPeriodInMonths),
            bounds.Max(bound => bound.MaximumLoanPeriodInMonths ?? LoanRequestValidator.MaximumLoanPeriodInMonths));
    }

    /// <summary>
    /// Lets a screen know whether a price can be used, for instance before offering a down payment slider
    /// that depends on it.
    /// </summary>
    public bool IsValidPurchasePrice(decimal purchasePrice) => LoanRequestValidator.IsValidPurchasePrice(purchasePrice);

    /// <summary>
    /// Tells whether choosing this type of vehicle can save the buyer money on the origination fee at any
    /// lender.
    /// </summary>
    public bool OffersFeeDiscount(RequestedVehicleCategory vehicleCategory)
    {
        if (!Enum.IsDefined(vehicleCategory))
            return false;

        var category = LoanRequestMapper.ToVehicleCategory(vehicleCategory);

        return _lenderProfiles.Values.Any(profile => profile.FeeCalculator.OffersDiscountFor(category));
    }

    /// <summary>
    /// Holds on to the lenders the engine started with, so later changes to the caller's list cannot alter
    /// the answers buyers get.
    /// </summary>
    private static Dictionary<string, LenderProfile> SnapshotProfiles(IReadOnlyDictionary<string, LenderProfile> lenderProfiles)
    {
        ArgumentNullException.ThrowIfNull(lenderProfiles);

        if (lenderProfiles.Values.Any(profile => profile is null))
            throw new ArgumentException("Profile in lender profiles must not be null.", nameof(lenderProfiles));

        return new Dictionary<string, LenderProfile>(lenderProfiles);
    }

    /// <summary>
    /// Gathers one lender's verdict and price for the loan, including the price of a loan it would refuse,
    /// so the buyer can see both.
    /// </summary>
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
