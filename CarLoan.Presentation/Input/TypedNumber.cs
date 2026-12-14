using System.Globalization;

namespace CarLoan.Presentation.Input;

public static class TypedNumber
{
    // The thousands dots the field shows while it is edited are not part of the number.
    public static decimal? Parse(string? text)
    {
        // Stryker disable once String: equivalent, because the null fallback only feeds a filter that keeps ASCII digits, and "Stryker was here!" has none, so a null input still leaves digits empty and Parse still returns null.
        string digits = new((text ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

        return decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out decimal value) ? value : null;
    }
}
