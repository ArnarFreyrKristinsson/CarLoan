namespace CarLoan.Application.Requests;

public static class LoanRequestValidator
{
    /// <summary>
    /// Far above any car loan, so lender rules still decide every real case. Whole kr as a
    /// <see langword="long"/>, which converts implicitly to <see langword="decimal"/>: a C#
    /// <see langword="decimal"/> const is not a true constant, it compiles to a static readonly field.
    /// </summary>
    public const long MaximumPurchasePrice = 1_000_000_000_000;

    /// <summary>Far above any car loan, so lender rules still decide every real case.</summary>
    public const int MaximumLoanPeriodInMonths = 1_200;

    internal const int ShortestWellFormedLoanPeriodInMonths = 1;

    // A price or a loan only has to be positive, so the smallest well-formed one in whole kr is 1.
    internal const int SmallestWholeAmount = 1;

    public static IReadOnlyList<InputError> Validate(LoanRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        List<InputError> errors = [.. ValidateAmounts(request.PurchasePrice, request.DownPayment)];

        if (request.LoanPeriodInMonths < ShortestWellFormedLoanPeriodInMonths)
            errors.Add(new(nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.MustBePositive));
        else if (request.LoanPeriodInMonths > MaximumLoanPeriodInMonths)
            errors.Add(new(nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.TooLarge));

        if (!Enum.IsDefined(request.CarCondition))
            errors.Add(new(nameof(LoanRequest.CarCondition), InputErrorKind.Unsupported));

        if (!Enum.IsDefined(request.VehicleCategory))
            errors.Add(new(nameof(LoanRequest.VehicleCategory), InputErrorKind.Unsupported));

        // Only a used car's age is checked: no rule reads a new car's age, so the mapper ignores it.
        if (request.CarCondition == RequestedCarCondition.Used)
        {
            if (request.CarAgeInYears is null)
                errors.Add(new(nameof(LoanRequest.CarAgeInYears), InputErrorKind.Required));
            else if (request.CarAgeInYears < 0)
                errors.Add(new(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative));
        }

        return errors;
    }

    internal static bool IsValidPurchasePrice(decimal purchasePrice) => ValidatePurchasePrice(purchasePrice) is null;

    private static List<InputError> ValidateAmounts(decimal purchasePrice, decimal downPayment)
    {
        List<InputError> errors = [];

        if (ValidatePurchasePrice(purchasePrice) is { } priceError)
            errors.Add(priceError);

        if (downPayment < 0)
            errors.Add(new(nameof(LoanRequest.DownPayment), InputErrorKind.MustNotBeNegative));
        else if (purchasePrice > 0 && downPayment >= purchasePrice)
            errors.Add(new(nameof(LoanRequest.DownPayment), InputErrorKind.MustBeLessThanPurchasePrice));

        return errors;
    }

    private static InputError? ValidatePurchasePrice(decimal purchasePrice) =>
        purchasePrice <= 0 ? new(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive)
        : purchasePrice > MaximumPurchasePrice ? new(nameof(LoanRequest.PurchasePrice), InputErrorKind.TooLarge)
        : null;
}
