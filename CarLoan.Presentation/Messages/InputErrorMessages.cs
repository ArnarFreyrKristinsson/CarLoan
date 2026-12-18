using CarLoan.Application.Requests;
using CarLoan.Presentation.Input;
using static CarLoan.Presentation.Wording.IcelandicFormat;

namespace CarLoan.Presentation.Messages;

internal static class InputErrorMessages
{
    public static ScreenMessage For(InputError error)
    {
        var kind = (error.Field, error.Kind) switch
        {
            (nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive) => MessageKind.PriceNotPositive,
            (nameof(LoanRequest.PurchasePrice), InputErrorKind.TooLarge) => MessageKind.PriceTooLarge,
            (nameof(LoanRequest.DownPayment), InputErrorKind.MustBeLessThanPurchasePrice) => MessageKind.NoLoan,
            (nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.MustBePositive) => MessageKind.TermNotPositive,
            (nameof(LoanRequest.LoanPeriodInMonths), InputErrorKind.TooLarge) => MessageKind.TermTooLarge,
            _ => MessageKind.InvalidValue
        };

        var field = error.Field switch
        {
            nameof(LoanRequest.CarAgeInYears) => InputField.CarAge,
            nameof(LoanRequest.PurchasePrice) => InputField.PurchasePrice,
            nameof(LoanRequest.DownPayment) => InputField.DownPayment,
            nameof(LoanRequest.LoanPeriodInMonths) => InputField.Term,
            _ => InputField.None
        };

        string? limit = kind switch
        {
            MessageKind.PriceNotPositive => Krona(0m),
            MessageKind.TermNotPositive => Months(0m),
            _ => null
        };

        return new(kind, field, LoanText.Fixed(kind, limit), limit);
    }

    public static ScreenMessage AsReason(ScreenMessage inputError) =>
        inputError with { Field = inputError.Kind == MessageKind.NoLoan ? InputField.DownPayment : InputField.None };
}
