using System.Globalization;

namespace CarLoan.Presentation.Input;

public static class TypedNumber
{
    // The thousands dots the field shows while it is edited are not part of the number.
    public static decimal? Parse(string? text)
    {
        // Stryker disable once String: equivalent, because the fallback only applies when text is null, and "Stryker was here!" has no ASCII digits, so both versions filter down to an empty digit string and Parse returns null either way.
        string digits = new((text ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

        return decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out decimal value) ? value : null;
    }
}
