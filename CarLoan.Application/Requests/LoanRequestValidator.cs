namespace CarLoan.Application.Requests;

public static class LoanRequestValidator
{
    // Stays a long: the contract publishes it as one.
    public const long MaximumPurchasePrice = 1_000_000_000_000;

    public const int MaximumLoanPeriodInMonths = 1_200;

    internal const int ShortestWellFormedLoanPeriodInMonths = 1;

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
