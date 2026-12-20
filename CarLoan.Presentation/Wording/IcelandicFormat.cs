using System.Globalization;

namespace CarLoan.Presentation.Wording;

public static class IcelandicFormat
{
    private static readonly CultureInfo _icelandic = CultureInfo.GetCultureInfo("is-IS");

    public static string Number(decimal value) => value.ToString("N0", _icelandic);

    public static string Krona(decimal value) => $"{Number(value)} kr.";

    // At least two decimals, more when the rate has them, so 1,125% does not read 1,13%.
    public static string Rate(decimal percent) => $"{percent.ToString("#,##0.00##", _icelandic)}%";

    public static string Ratio(decimal percent) => $"{percent.ToString("N1", _icelandic)}%";

    public static string Limit(decimal percent) => $"{percent.ToString("0.##", _icelandic)}%";

    public static string Months(decimal months) => $"{Number(months)} mánuðir";

    public static string MonthsAfterPreposition(decimal months) => $"{Number(months)} mánuði";

    public static string MonthsAfterTil(decimal months) => $"{Number(months)} mánaða";

    public static string MonthsShort(decimal months) => $"{Number(months)} mán.";

    public static string Years(decimal years) => $"{Number(years)} ár";

    internal const string NoFigure = "—";

    internal static string OrNoFigure(decimal? value, Func<decimal, string> format) =>
        value is decimal number ? format(number) : NoFigure;
}
