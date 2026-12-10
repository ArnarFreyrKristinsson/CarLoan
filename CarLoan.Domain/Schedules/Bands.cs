using CarLoan.Domain.Guards;

namespace CarLoan.Domain.Schedules;

internal static class Bands
{
    public static IReadOnlyList<TBand> ValidateAndSort<TBand>(
        IReadOnlyList<TBand> bands, Func<TBand, decimal> upperBound, string parameterName)
        where TBand : class
    {
        Guard.NoNullElements(bands, parameterName);

        if (bands.Count == 0)
            throw new ArgumentException("Band list must not be empty.", parameterName);

        if (bands.GroupBy(upperBound).Any(group => group.Count() > 1))
            throw new ArgumentException("Band list must not contain duplicate upper bounds.", parameterName);

        return [.. bands.OrderBy(upperBound)];
    }

    // Bands are inclusive at the top: a value on a band's upper bound falls in that band.
    public static TBand? Covering<TBand>(IReadOnlyList<TBand> sortedBands, Func<TBand, decimal> upperBound, decimal value)
        where TBand : class =>
        sortedBands.FirstOrDefault(band => value <= upperBound(band));
}
