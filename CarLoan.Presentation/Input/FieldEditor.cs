using System.Globalization;
using CarLoan.Presentation.Wording;

namespace CarLoan.Presentation.Input;

public sealed class FieldEditor
{
    private bool _isEditing;
    private bool _typedSinceFocus;

    public string Text { get; private set; } = string.Empty;

    // Never changes the number the user is typing. The thousands dots digits-only.js adds as they
    // type never change a digit.
    public void Show(decimal? value)
    {
        if (!_isEditing)
            Text = Written(value);
    }

    public void Focus()
    {
        _isEditing = true;
        _typedSinceFocus = false;
    }

    public void Type(string? text)
    {
        Text = text ?? string.Empty;
        _typedSinceFocus = true;
    }

    public FieldCommit CommitTyping() => new(TypedNumber.Parse(Text), CommitSource.TypingPause);

    public FieldCommit? Leave()
    {
        _isEditing = false;

        decimal? value = TypedNumber.Parse(Text);
        Text = Written(value);

        // Passing through a field without typing in it is not a choice.
        return _typedSinceFocus ? new(value, CommitSource.LeftField) : null;
    }

    public FieldCommit? Slide(string? sliderValue)
    {
        if (!decimal.TryParse(sliderValue, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
            return null;

        Text = Written(value);
        return new(value, CommitSource.Slider);
    }

    private static string Written(decimal? value) => value is decimal number ? IcelandicFormat.Number(number) : string.Empty;
}
