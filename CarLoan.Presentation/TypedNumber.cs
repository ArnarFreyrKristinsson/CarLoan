using System.Globalization;

namespace CarLoan.Presentation;

public static class TypedNumber
{
    // The thousands dots the field shows while it is edited are not part of the number.
    public static decimal? Parse(string? text)
    {
        string digits = new((text ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

        return decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out decimal value) ? value : null;
    }
}
