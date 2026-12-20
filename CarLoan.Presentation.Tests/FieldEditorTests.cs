using FluentAssertions;
namespace CarLoan.Presentation.Tests;

public class FieldEditorTests
{
    [Fact]
    public void Show_WritesValueWithThousandsDots_WhenNotEditing()
    {
        var editor = new FieldEditor();

        editor.Show(5_000_000m);

        editor.Text.Should().Be("5.000.000");
    }

    [Fact]
    public void Show_LeavesFieldEmpty_WhenNoValue()
    {
        var editor = new FieldEditor();
        editor.Show(5_000_000m);

        editor.Show(null);

        editor.Text.Should().BeEmpty();
    }

    [Fact]
    public void Text_IsEmpty_WhenNoValueShownYet()
    {
        var editor = new FieldEditor();

        editor.Text.Should().BeEmpty();
    }

    [Fact]
    public void Slide_LeavesFieldEmpty_WhenSliderSentNoNumberBeforeAnyValue()
    {
        var editor = new FieldEditor();

        editor.Slide(null);

        editor.Text.Should().BeEmpty();
    }

    [Fact]
    public void Show_KeepsTypedText_WhenUserIsTyping()
    {
        var editor = new FieldEditor();
        editor.Show(5_000_000m);
        editor.Focus();
        editor.Type("4");

        editor.Show(900_000m);

        editor.Text.Should().Be("4");
    }

    [Fact]
    public void Show_WritesValue_WhenUserHasLeftField()
    {
        var editor = new FieldEditor();
        editor.Focus();
        editor.Type("4");
        editor.Leave();

        editor.Show(900_000m);

        editor.Text.Should().Be("900.000");
    }

    [Fact]
    public void CommitTyping_CommitsTypedValueAsTypingPause_WhenUserPausesTyping()
    {
        var editor = new FieldEditor();
        editor.Focus();
        editor.Type("4.500.000");

        editor.CommitTyping().Should().Be(new FieldCommit(4_500_000m, CommitSource.TypingPause));
    }

    [Fact]
    public void CommitTyping_CommitsEmptyValue_WhenUserClearedField()
    {
        var editor = new FieldEditor();
        editor.Show(5_000_000m);
        editor.Focus();
        editor.Type("");

        editor.CommitTyping().Should().Be(new FieldCommit(null, CommitSource.TypingPause));
    }

    [Fact]
    public void Type_LeavesFieldEmpty_WhenInputSentNoValue()
    {
        var editor = new FieldEditor();
        editor.Show(5_000_000m);
        editor.Focus();

        editor.Type(null);
        editor.Show(900_000m);

        editor.Text.Should().BeEmpty();
    }

    [Fact]
    public void Leave_CommitsTypedValueAsLeftField_WhenUserTyped()
    {
        var editor = new FieldEditor();
        editor.Focus();
        editor.Type("6000000");

        editor.Leave().Should().Be(new FieldCommit(6_000_000m, CommitSource.LeftField));
    }

    [Fact]
    public void Leave_WritesValueWithThousandsDots_WhenUserTyped()
    {
        var editor = new FieldEditor();
        editor.Focus();
        editor.Type("6000000");

        editor.Leave();

        editor.Text.Should().Be("6.000.000");
    }

    [Fact]
    public void Leave_CommitsNothing_WhenUserOnlyPassedThrough()
    {
        var editor = new FieldEditor();
        editor.Show(5_000_000m);
        editor.Focus();

        editor.Leave().Should().BeNull();
    }

    [Fact]
    public void Leave_CommitsEmptyValueAndEmptiesField_WhenUserClearedField()
    {
        var editor = new FieldEditor();
        editor.Show(5_000_000m);
        editor.Focus();
        editor.Type("");

        editor.Leave().Should().Be(new FieldCommit(null, CommitSource.LeftField));
        editor.Text.Should().BeEmpty();
    }

    [Fact]
    public void Leave_CommitsNothing_WhenTypingWasBeforeAnEarlierVisit()
    {
        var editor = new FieldEditor();
        editor.Focus();
        editor.Type("4");
        editor.Leave();
        editor.Focus();

        editor.Leave().Should().BeNull();
    }

    [Fact]
    public void Slide_CommitsSliderValue_WhenSliderMoved()
    {
        var editor = new FieldEditor();

        editor.Slide("4900000").Should().Be(new FieldCommit(4_900_000m, CommitSource.Slider));
    }

    [Fact]
    public void Slide_WritesSliderValueInField_WhenSliderMoved()
    {
        var editor = new FieldEditor();

        editor.Slide("4900000");

        editor.Text.Should().Be("4.900.000");
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData(null)]
    public void Slide_CommitsNothing_WhenSliderSentNoNumber(string? raw)
    {
        var editor = new FieldEditor();
        editor.Show(5_000_000m);

        editor.Slide(raw).Should().BeNull();
        editor.Text.Should().Be("5.000.000");
    }
}
