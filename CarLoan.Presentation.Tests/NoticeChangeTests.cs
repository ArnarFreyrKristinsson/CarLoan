using FluentAssertions;

namespace CarLoan.Presentation.Tests;

public class NoticeChangeTests
{
    [Fact]
    public void Show_ShowsGivenNotice_WhenScreenChangedDownPayment()
    {
        var notice = new Notice(NoticeKind.DownPaymentLoweredToPrice, "any");

        var change = NoticeChange.Show(notice);

        change.Action.Should().Be(NoticeAction.Show);
        change.Notice.Should().Be(notice);
    }
}
