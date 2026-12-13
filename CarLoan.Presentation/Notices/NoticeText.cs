namespace CarLoan.Presentation.Notices;

internal static class NoticeText
{
    public static Notice Of(NoticeKind kind) => new(kind, kind switch
    {
        NoticeKind.DigitsOnly => "Aðeins tölustafir.",
        NoticeKind.WholeNumbersOnly => "Aðeins heilar tölur, án kommu.",
        NoticeKind.DotsAreAdded => "Punktarnir bætast við sjálfkrafa.",
        NoticeKind.PasteNotAnAmount => "Þetta er ekki tala. Dæmi: 4.500.000",
        NoticeKind.PasteNotAWholeNumber => "Þetta er ekki tala. Sláðu inn heila tölu.",
        NoticeKind.TooManyDigits => "Of margir tölustafir fyrir þennan reit.",
        NoticeKind.DownPaymentLoweredToPrice => "Útborgunin var lækkuð niður í kaupverðið.",
        NoticeKind.DownPaymentBackToChosen => "Útborgunin er aftur sú sem þú valdir.",
        NoticeKind.DownPaymentRaisedWithPrice => "Útborgunin var hækkuð með kaupverðinu.",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    });
}
