using CarLoan.Presentation.Input;
using CarLoan.Presentation.Notices;

namespace CarLoan.Presentation.Screen;

internal sealed class DownPaymentChoice(decimal? chosen)
{
    private decimal? _chosen = chosen;

    public decimal? Value { get; private set; } = chosen;

    public NoticeChange Choose(FieldCommit commit, decimal? price)
    {
        bool leftAbovePrice = commit.Source == CommitSource.LeftField && commit.Value > price;
        Value = leftAbovePrice ? price : commit.Value;
        _chosen = Value;

        return leftAbovePrice
            ? NoticeChange.Show(NoticeText.Of(NoticeKind.DownPaymentLoweredToPrice))
            : NoticeChange.Clear;
    }

    public NoticeChange FollowPrice(decimal? price)
    {
        if (price is not decimal top || _chosen is not decimal chosen)
            return NoticeChange.Keep;

        decimal fitted = Math.Min(chosen, top);
        if (fitted == Value)
            return NoticeChange.Keep;

        bool lowered = Value is decimal current && fitted < current;
        Value = fitted;

        return NoticeChange.Show(NoticeText.Of(
            lowered ? NoticeKind.DownPaymentLoweredToPrice
            : fitted == chosen ? NoticeKind.DownPaymentBackToChosen
            : NoticeKind.DownPaymentRaisedWithPrice));
    }
}
