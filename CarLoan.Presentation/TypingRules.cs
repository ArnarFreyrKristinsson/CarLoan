using System.Globalization;
using CarLoan.Application.Requests;

namespace CarLoan.Presentation;

public sealed record TypingRules(
    int MaxDigits,
    bool GroupsThousands,
    Notice NotADigit,
    Notice CommaTyped,
    Notice DotTyped,
    Notice PasteRefused,
    Notice TooManyDigits)
{
    // No more digits than the engine's input bounds need.
    private static readonly int _amountDigits = DigitsIn(LoanRequestValidator.MaximumPurchasePrice);
    private static readonly int _termDigits = DigitsIn(LoanRequestValidator.MaximumLoanPeriodInMonths);
    private const int CarAgeDigits = 2;
    private const int DigitsInAThousand = 4;

    public static TypingRules For(InputField field) => field switch
    {
        InputField.PurchasePrice or InputField.DownPayment => Rules(_amountDigits, isAmount: true),
        InputField.Term => Rules(_termDigits, isAmount: false),
        InputField.CarAge => Rules(CarAgeDigits, isAmount: false),
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, null)
    };

    // Only a krónur amount is typed with thousands dots; elsewhere a dot means a decimal point.
    private static TypingRules Rules(int maxDigits, bool isAmount) => new(
        maxDigits,
        maxDigits >= DigitsInAThousand,
        Notices.Of(NoticeKind.DigitsOnly),
        Notices.Of(NoticeKind.WholeNumbersOnly),
        Notices.Of(isAmount ? NoticeKind.DotsAreAdded : NoticeKind.WholeNumbersOnly),
        Notices.Of(isAmount ? NoticeKind.PasteNotAnAmount : NoticeKind.PasteNotAWholeNumber),
        Notices.Of(NoticeKind.TooManyDigits));

    private static int DigitsIn(long bound) => bound.ToString(CultureInfo.InvariantCulture).Length;
}
