using System.Numerics;

namespace CarLoan.Domain.Guards;

internal static class Guard
{
    /// <summary>
    /// Stops a limit, rate or band of zero or less from entering a lender's setup, where it would quietly
    /// give wrong answers.
    /// </summary>
    public static T Positive<T>(T value, string parameterName) where T : INumber<T> =>
        value > T.Zero
            ? value
            : throw new ArgumentOutOfRangeException(parameterName, value, "Value must be positive.");

    /// <summary>
    /// Stops negative fees, discounts and car ages, while still allowing zero for a lender that charges
    /// nothing or a car under a year old.
    /// </summary>
    public static T NonNegative<T>(T value, string parameterName) where T : INumber<T> =>
        value >= T.Zero
            ? value
            : throw new ArgumentOutOfRangeException(parameterName, value, "Value must not be negative.");

    /// <summary>
    /// Stops a percentage that makes no sense, such as a fee discount of more than 100%.
    /// </summary>
    public static decimal InRange(decimal value, decimal minimum, decimal maximum, string parameterName) =>
        value >= minimum && value <= maximum
            ? value
            : throw new ArgumentOutOfRangeException(parameterName, value, $"Value must be between {minimum} and {maximum}.");

    /// <summary>
    /// Makes a missing part of a lender's setup fail where it is put together, not later in the middle of a
    /// buyer's calculation.
    /// </summary>
    public static T NotNull<T>(T? value, string parameterName) where T : class =>
        value ?? throw new ArgumentNullException(parameterName);

    /// <summary>
    /// Catches an empty entry in a lender's rules or price bands at setup, before any loan is checked
    /// against them.
    /// </summary>
    public static IReadOnlyList<T> NoNullElements<T>(IReadOnlyList<T> values, string parameterName) where T : class
    {
        ArgumentNullException.ThrowIfNull(values, parameterName);

        return values.Any(value => value is null)
            ? throw new ArgumentException("Collection must not contain null entries.", parameterName)
            : values;
    }
}