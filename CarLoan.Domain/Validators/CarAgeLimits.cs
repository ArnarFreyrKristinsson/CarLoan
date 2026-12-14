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

    public int MaximumCombinedYearsFor(decimal loanRatio) =>
        loanRatio > LoanRatioThreshold
            ? MaximumCombinedYearsAboveThreshold
            : MaximumCombinedYearsWithinThreshold;
}
