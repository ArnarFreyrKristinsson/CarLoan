namespace CarLoan.Domain.Models;

public sealed record PricingGap(PricingGapCode Code, decimal Minimum, decimal Maximum);
