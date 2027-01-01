using CarLoan.Domain.Guards;

namespace CarLoan.Domain.Schedules;

internal static class Bands
{
    /// <summary>
    /// Makes sure a lender's rate or fee bands can be trusted before any loan is priced from them, whatever
    /// order the settings list them in.
    /// </summary>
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

    /// <summary>
    /// Finds the band of a lender's price list that a loan belongs to, so rates and fees treat their
    /// boundaries the same way.
    /// </summary>
    public static TBand? Covering<TBand>(IReadOnlyList<TBand> sortedBands, Func<TBand, decimal> upperBound, decimal value)
        where TBand : class =>
        sortedBands.FirstOrDefault(band => value <= upperBound(band));
}
