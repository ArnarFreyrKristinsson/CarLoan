using FluentAssertions;
namespace CarLoan.Presentation.Tests;

public class TypedNumberTests
{
    [Theory]
    [InlineData("4500000", 4_500_000)]
    [InlineData("4.500.000", 4_500_000)]
    [InlineData("1.200", 1_200)]
    [InlineData("007", 7)]
    [InlineData("0", 0)]
    public void Parse_ReadsDigits_WhenTextHasDigits(string text, decimal expected) =>
        TypedNumber.Parse(text).Should().Be(expected);

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("kr.")]
    [InlineData(null)]
    public void Parse_IsEmpty_WhenTextHasNoDigits(string? text) =>
        TypedNumber.Parse(text).Should().BeNull();
}
