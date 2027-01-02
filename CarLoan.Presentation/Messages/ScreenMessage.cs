using CarLoan.Presentation.Input;

namespace CarLoan.Presentation.Messages;

public sealed record ScreenMessage(
    MessageKind Kind,
    InputField Field,
    string Text,
    string? Limit = null,
    string? Basis = null,
    string? Threshold = null,
    string? TermWithinThreshold = null,
    string? LimitWithinThreshold = null);
