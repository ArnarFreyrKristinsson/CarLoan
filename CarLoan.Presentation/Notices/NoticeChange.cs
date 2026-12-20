namespace CarLoan.Presentation.Notices;

public sealed record NoticeChange
{
    private NoticeChange(NoticeAction action, Notice? notice)
    {
        Action = action;
        Notice = notice;
    }

    public static NoticeChange Keep { get; } = new(NoticeAction.Keep, null);

    public static NoticeChange Clear { get; } = new(NoticeAction.Clear, null);

    public NoticeAction Action { get; }

    public Notice? Notice { get; }

    public static NoticeChange Show(Notice notice) => new(NoticeAction.Show, notice);
}
