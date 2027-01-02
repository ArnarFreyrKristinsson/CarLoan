namespace CarLoan.Application.Requests;

public static class LoanRequestValidator
{
    // Stays a long: the contract publishes it as one.
    public const long MaximumPurchasePrice = 1_000_000_000_000;

    public const int MaximumLoanPeriodInMonths = 1_200;

    internal const int ShortestWellFormedLoanPeriodInMonths = 1;

    internal const int SmallestWholeAmount = 1;

    /// <summary>
    /// Finds every input that makes no sense as a loan, so the buyer can correct them all at once and
    /// lenders only see requests they can answer.
    /// </summary>
    public static IReadOnlyList<InputError> Validate(LoanRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        List<InputError> errors = [];

        if (ValidatePurchasePrice(request.PurchasePrice) is { } priceError)
            errors.Add(priceError);

        if (request.DownPayment < 0)
            errors.Add(new(nameof(LoanRequest.DownPayment), InputErrorKind.MustNotBeNegative));
        else if (request.PurchasePrice > 0 && request.DownPayment >= request.PurchasePrice)
            errors.Add(new(nameof(LoanRequest.DownPayment), InputErrorKind.MustBeLessThanPurchasePrice));

        if (request.LoanPeriodInMonths < ShortestWellFormedLoanPeriodInMonths)
            errors.Add(new(nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.MustBePositive));
        else if (request.LoanPeriodInMonths > MaximumLoanPeriodInMonths)
            errors.Add(new(nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.TooLarge));

        if (!Enum.IsDefined(request.CarCondition))
            errors.Add(new(nameof(LoanRequest.CarCondition), InputErrorKind.Unsupported));

        if (!Enum.IsDefined(request.VehicleCategory))
            errors.Add(new(nameof(LoanRequest.VehicleCategory), InputErrorKind.Unsupported));

        if (request.CarCondition == RequestedCarCondition.Used)
        {
            if (request.CarAgeInYears is null)
                errors.Add(new(nameof(LoanRequest.CarAgeInYears), InputErrorKind.Required));
            else if (request.CarAgeInYears < 0)
                errors.Add(new(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative));
        }

        return errors;
    }

    /// <summary>
    /// Answers whether a price is usable on its own, for figures and sliders that only depend on the price.
    /// </summary>
    internal static bool IsValidPurchasePrice(decimal purchasePrice) => ValidatePurchasePrice(purchasePrice) is null;

    /// <summary>
    /// Holds the one definition of an acceptable price, so a full request and a price checked alone never
    /// disagree.
    /// </summary>
    private static InputError? ValidatePurchasePrice(decimal purchasePrice) =>
        purchasePrice <= 0 ? new(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive)
        : purchasePrice > MaximumPurchasePrice ? new(nameof(LoanRequest.PurchasePrice), InputErrorKind.TooLarge)
        : null;
}
