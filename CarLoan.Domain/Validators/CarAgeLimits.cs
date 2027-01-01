using CarLoan.Domain.Guards;

namespace CarLoan.Domain.Validators;

public sealed record CarAgeLimits(
    decimal LoanRatioThreshold,
    int MaximumCombinedYearsAboveThreshold,
    int MaximumCombinedYearsWithinThreshold)
{
    public decimal LoanRatioThreshold { get; } = Guard.Positive(LoanRatioThreshold, nameof(LoanRatioThreshold));
    public int MaximumCombinedYearsAboveThreshold { get; } = Guard.Positive(MaximumCombinedYearsAboveThreshold, nameof(MaximumCombinedYearsAboveThreshold));
    public int MaximumCombinedYearsWithinThreshold { get; } = Guard.Positive(MaximumCombinedYearsWithinThreshold, nameof(MaximumCombinedYearsWithinThreshold));

    /// <summary>
    /// Gives how old a used car may be by the end of its loan, which is stricter when more of the price is
    /// borrowed.
    /// </summary>
    public int MaximumCombinedYearsFor(decimal loanRatio) =>
        loanRatio > LoanRatioThreshold
            ? MaximumCombinedYearsAboveThreshold
            : MaximumCombinedYearsWithinThreshold;
}
