namespace CarLoan.Domain.Fees;

public sealed record OriginationFee(decimal Amount, decimal AmountSaved, bool DiscountApplies, decimal EffectiveRate, bool MinimumFeeApplied);
