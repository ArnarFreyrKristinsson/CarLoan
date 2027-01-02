namespace CarLoan.Presentation.Notices;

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
