using FluentAssertions;

namespace CarLoan.Presentation.Tests;

// The component acts on a change's action alone, so the factory must say what it does.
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
