using FluentAssertions;

namespace CarLoan.Presentation.Tests;

// US-6 AC11 (digits only), N5 (no more digits than the engine's input bounds need,
// docs/api-contract.md "Input errors") and the story review's settlement 5 (thousands dots in the
// krónur fields as the user types; a typed dot elsewhere means a decimal point).
public class TypingRulesTests
{
    // MaximumPurchasePrice is 10¹² kr.: 13 digits. MaximumLoanPeriodInMonths is 1.200: 4 digits.
    [Theory]
    [InlineData(InputField.PurchasePrice, 13)]
    [InlineData(InputField.DownPayment, 13)]
    [InlineData(InputField.Term, 4)]
    public void MaxDigits_IsDigitsOfEngineBound_WhenFieldHasEngineBound(InputField field, int expected) =>
        TypingRules.For(field).MaxDigits.Should().Be(expected);

    [Fact]
    public void MaxDigits_IsTwo_WhenCarAge() =>
        TypingRules.For(InputField.CarAge).MaxDigits.Should().Be(2);

    [Theory]
    [InlineData(InputField.PurchasePrice, true)]
    [InlineData(InputField.DownPayment, true)]
    [InlineData(InputField.Term, true)]
    [InlineData(InputField.CarAge, false)]
    public void GroupsThousands_OnlyWhereFieldCanReachThousands_WhenTyping(InputField field, bool expected) =>
        TypingRules.For(field).GroupsThousands.Should().Be(expected);

    [Theory]
    [InlineData(InputField.PurchasePrice, NoticeKind.DotsAreAdded)]
    [InlineData(InputField.DownPayment, NoticeKind.DotsAreAdded)]
    [InlineData(InputField.Term, NoticeKind.WholeNumbersOnly)]
    [InlineData(InputField.CarAge, NoticeKind.WholeNumbersOnly)]
    public void DotTyped_SaysDotsAreAddedOnlyForAmounts_WhenDotRefused(InputField field, NoticeKind expected) =>
        TypingRules.For(field).DotTyped.Kind.Should().Be(expected);

    [Theory]
    [InlineData(InputField.PurchasePrice, NoticeKind.PasteNotAnAmount)]
    [InlineData(InputField.DownPayment, NoticeKind.PasteNotAnAmount)]
    [InlineData(InputField.Term, NoticeKind.PasteNotAWholeNumber)]
    [InlineData(InputField.CarAge, NoticeKind.PasteNotAWholeNumber)]
    public void PasteRefused_GivesExampleThatFitsField_WhenPasteRefused(InputField field, NoticeKind expected) =>
        TypingRules.For(field).PasteRefused.Kind.Should().Be(expected);

    [Theory]
    [InlineData(InputField.PurchasePrice)]
    [InlineData(InputField.Term)]
    [InlineData(InputField.CarAge)]
    public void OtherRefusals_AreTheSameForEveryField_WhenKeystrokeRefused(InputField field)
    {
        var rules = TypingRules.For(field);

        rules.NotADigit.Kind.Should().Be(NoticeKind.DigitsOnly);
        rules.CommaTyped.Kind.Should().Be(NoticeKind.WholeNumbersOnly);
        rules.TooManyDigits.Kind.Should().Be(NoticeKind.TooManyDigits);
    }

    // Plan, N5/S5 review finding "A refused comma or paste was silent" and "A typed dot got the
    // comma note": every refused keystroke gets a note saying why. A blank note is a silent
    // refusal, whatever its kind. Presence only; the wording is not asserted.
    [Theory]
    [InlineData(InputField.PurchasePrice)]
    [InlineData(InputField.DownPayment)]
    [InlineData(InputField.Term)]
    [InlineData(InputField.CarAge)]
    public void Refusals_AreNeverSilent_WhenKeystrokeRefused(InputField field)
    {
        var rules = TypingRules.For(field);

        rules.NotADigit.Text.Should().NotBeNullOrWhiteSpace();
        rules.CommaTyped.Text.Should().NotBeNullOrWhiteSpace();
        rules.DotTyped.Text.Should().NotBeNullOrWhiteSpace();
        rules.PasteRefused.Text.Should().NotBeNullOrWhiteSpace();
        rules.TooManyDigits.Text.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void For_Throws_WhenFieldIsNoInput() =>
        FluentActions.Invoking(() => TypingRules.For(InputField.None)).Should().Throw<ArgumentOutOfRangeException>();
}
