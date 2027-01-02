using FluentAssertions;
namespace CarLoan.Presentation.Tests;

public class IcelandicFormatTests
{
    [Theory]
    [InlineData(0, "0")]
    [InlineData(999, "999")]
    [InlineData(1_000, "1.000")]
    [InlineData(1_200, "1.200")]
    [InlineData(1_331_826, "1.331.826")]
    public void Number_GroupsThousandsWithDots_WhenWholeNumber(decimal value, string expected) =>
        IcelandicFormat.Number(value).Should().Be(expected);

    [Theory]
    [InlineData(0, "0 kr.")]
    [InlineData(1_500, "1.500 kr.")]
    [InlineData(1_331_826, "1.331.826 kr.")]
    [InlineData(30_000_000, "30.000.000 kr.")]
    public void Krona_WritesWholeKronurWithKr_WhenAmount(decimal value, string expected) =>
        IcelandicFormat.Krona(value).Should().Be(expected);

    [Theory]
    [InlineData(69_624.43, "69.624 kr.")]
    [InlineData(69_624.5, "69.625 kr.")]
    [InlineData(69_624.49, "69.624 kr.")]
    [InlineData(0.5, "1 kr.")]
    public void Krona_RoundsToNearestKronaHalvesUp_WhenAmountHasOre(decimal value, string expected) =>
        IcelandicFormat.Krona(value).Should().Be(expected);

    [Theory]
    [InlineData(10.95, "10,95%")]
    [InlineData(10.75, "10,75%")]
    [InlineData(1.6, "1,60%")]
    [InlineData(2.2, "2,20%")]
    [InlineData(1.125, "1,125%")]
    public void Rate_ShowsRateExactlyAsItApplies_WhenRate(decimal percent, string expected) =>
        IcelandicFormat.Rate(percent).Should().Be(expected);

    [Theory]
    [InlineData(80.0, "80,0%")]
    [InlineData(80.1, "80,1%")]
    [InlineData(0, "0,0%")]
    [InlineData(100, "100,0%")]
    public void Ratio_ShowsOneDecimal_WhenRatio(decimal percent, string expected) =>
        IcelandicFormat.Ratio(percent).Should().Be(expected);

    [Theory]
    [InlineData(90, "90%")]
    [InlineData(80, "80%")]
    [InlineData(80.5, "80,5%")]
    public void Limit_ShowsNoTrailingZeros_WhenLimitFromRules(decimal percent, string expected) =>
        IcelandicFormat.Limit(percent).Should().Be(expected);

    // Decimal literals keep their scale; [InlineData] doubles would drop it.
    public static TheoryData<decimal, string> LimitsWrittenWithTrailingZeros => new()
    {
        { 80.0m, "80%" },
        { 90.00m, "90%" },
        { 80.50m, "80,5%" },
    };

    [Theory]
    [MemberData(nameof(LimitsWrittenWithTrailingZeros))]
    public void Limit_ShowsNoTrailingZeros_WhenLimitCarriesDecimalPlaces(decimal percent, string expected) =>
        IcelandicFormat.Limit(percent).Should().Be(expected);

    [Theory]
    [InlineData(6, "6 mánuðir")]
    [InlineData(84, "84 mánuðir")]
    [InlineData(1_200, "1.200 mánuðir")]
    public void Months_WritesTermInMonths_WhenTerm(decimal months, string expected) =>
        IcelandicFormat.Months(months).Should().Be(expected);

    [Theory]
    [InlineData(48, "48 mánuði")]
    [InlineData(72, "72 mánuði")]
    public void MonthsAfterPreposition_WritesTermInMonths_WhenTermFollowsPreposition(decimal months, string expected) =>
        IcelandicFormat.MonthsAfterPreposition(months).Should().Be(expected);

    [Theory]
    [InlineData(84, "84 mánaða")]
    [InlineData(1_200, "1.200 mánaða")]
    public void MonthsAfterTil_WritesTermInMonths_WhenTermFollowsTil(decimal months, string expected) =>
        IcelandicFormat.MonthsAfterTil(months).Should().Be(expected);

    [Theory]
    [InlineData(6, "6 mán.")]
    [InlineData(48, "48 mán.")]
    [InlineData(1_200, "1.200 mán.")]
    public void MonthsShort_WritesTermInShortMonths_WhenTermBesideSlider(decimal months, string expected) =>
        IcelandicFormat.MonthsShort(months).Should().Be(expected);

    [Theory]
    [InlineData(0, "0 ár")]
    [InlineData(5, "5 ár")]
    [InlineData(12, "12 ár")]
    public void Years_WritesWholeYears_WhenCarAge(decimal years, string expected) =>
        IcelandicFormat.Years(years).Should().Be(expected);
}
