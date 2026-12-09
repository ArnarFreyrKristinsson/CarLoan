namespace CarLoan.Presentation;

public enum NoticeKind
{
    DigitsOnly,
    WholeNumbersOnly,
    DotsAreAdded,
    PasteNotAnAmount,
    PasteNotAWholeNumber,
    TooManyDigits,
    DownPaymentLoweredToPrice,
    DownPaymentBackToChosen,
    DownPaymentRaisedWithPrice
}
