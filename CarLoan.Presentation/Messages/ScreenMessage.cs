using CarLoan.Presentation.Input;

namespace CarLoan.Presentation.Messages;

// Every figure a message states is carried here as well as in its text, and the text is built from
// these, so each figure can be checked against the engine. Basis is the figure the limit follows
// from, for the messages that state one. Threshold and TermWithinThreshold are the other way out a
// message offers: the financing ratio to come down to, and the longest term open at or below it.
// LimitWithinThreshold is the limit at or below the threshold, for a message that rules that way out.
public sealed record ScreenMessage(
    MessageKind Kind,
    InputField Field,
    string Text,
    string? Limit = null,
    string? Basis = null,
    string? Threshold = null,
    string? TermWithinThreshold = null,
    string? LimitWithinThreshold = null);
