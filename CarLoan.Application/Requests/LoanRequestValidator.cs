namespace CarLoan.Application.Requests;

/// <summary>
/// Checks that a request is well formed enough to evaluate. Whether a lender accepts the loan
/// is a separate question, answered by the lender rules.
/// </summary>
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

    public static IReadOnlyList<InputError> Validate(LoanRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        List<InputError> errors = [.. ValidateAmounts(request.PurchasePrice, request.DownPayment)];

        if (request.LoanPeriodInMonths <= 0)
            errors.Add(new(nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.MustBePositive));
        else if (request.LoanPeriodInMonths > MaximumLoanPeriodInMonths)
            errors.Add(new(nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.TooLarge));

        if (!Enum.IsDefined(request.CarCondition))
            errors.Add(new(nameof(LoanRequest.CarCondition), InputErrorKind.Unsupported));

        if (!Enum.IsDefined(request.VehicleCategory))
            errors.Add(new(nameof(LoanRequest.VehicleCategory), InputErrorKind.Unsupported));

        if (request.CarAgeInYears < 0)
            errors.Add(new(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative));

        return errors;
    }

    /// <summary>The <see cref="LoanRequest.PurchasePrice"/> and <see cref="LoanRequest.DownPayment"/> errors of a request.</summary>
    internal static IReadOnlyList<InputError> ValidateAmounts(decimal purchasePrice, decimal downPayment)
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

    /// <summary>The <see cref="LoanRequest.PurchasePrice"/> error of a request, or null when the price is well formed.</summary>
    internal static InputError? ValidatePurchasePrice(decimal purchasePrice) =>
        purchasePrice <= 0 ? new(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive)
        : purchasePrice > MaximumPurchasePrice ? new(nameof(LoanRequest.PurchasePrice), InputErrorKind.TooLarge)
        : null;
}
