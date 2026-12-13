namespace CarLoan.Presentation.Screen;

// The ends bound the slider only, never the value.
public sealed record SliderRange(decimal Minimum, decimal Maximum, decimal Step, bool IsDisabled)
{
    private const int FractionDecimals = 5;

    // A bottom end above the top one would make Math.Clamp throw while the slider renders.
    public decimal Maximum { get; } = Math.Max(Maximum, Minimum);

    public decimal ValueOnTrack(decimal? value) => Math.Clamp(value ?? Minimum, Minimum, Maximum);

    public decimal FractionAlong(decimal value) =>
        Maximum == Minimum ? 0m : Math.Round((ValueOnTrack(value) - Minimum) / (Maximum - Minimum), FractionDecimals);
}
