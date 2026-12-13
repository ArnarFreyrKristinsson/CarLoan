using CarLoan.Presentation.Input;

namespace CarLoan.Presentation.Messages;

// The prompt for the first input the screen still needs before it can ask the engine.
internal static class MissingInputMessages
{
    public static ScreenMessage For(InputField field)
    {
        var kind = field switch
        {
            InputField.CarAge => MessageKind.EnterCarAge,
            InputField.PurchasePrice => MessageKind.EnterPrice,
            InputField.DownPayment => MessageKind.EnterDownPayment,
            InputField.Term => MessageKind.EnterTerm,
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, null)
        };

        return new(kind, InputField.None, LoanText.Fixed(kind));
    }
}
