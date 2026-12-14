namespace CarLoan.Presentation.Messages;

// What the car's age leaves of the term, read off the engine's answer: whether a term change can
// still make a loan, so the term messages never offer one that cannot.
internal enum TermOutlook
{
    Open,
    OpenAtLowerFinancing,
    ClosedForCar
}
