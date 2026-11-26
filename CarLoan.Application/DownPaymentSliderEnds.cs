namespace CarLoan.Application;

/// <summary>
/// The ends of the screen's down payment slider (US-6 AC6). They bound the slider, never the down
/// payment: a down payment outside them is still a valid request.
/// </summary>
/// <param name="Minimum">The lowest down payment any lender accepts, in kr; 0 when no lender sets one.</param>
/// <param name="Maximum">
/// 97% of the purchase price rounded down to a whole <see cref="Step"/>, in kr; null when there is no
/// well-formed price, or when it would not be above <paramref name="Minimum"/>, so the slider has no range.
/// </param>
public sealed record DownPaymentSliderEnds(decimal Minimum, decimal? Maximum)
{
    /// <summary>The slider's step, in whole kr.</summary>
    public const long Step = 10_000;

    /// <summary>
    /// The share of the price the slider runs to: the screen's limit, an owner decision
    /// (2026-11-26), not a lender rule.
    /// </summary>
    internal const decimal ShareOfPrice = 0.97m;
}
