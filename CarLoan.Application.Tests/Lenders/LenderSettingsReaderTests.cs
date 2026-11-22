using System.Text;
using System.Text.Json;
using CarLoan.Application.Lenders;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;
using FluentAssertions;
using Xunit;

namespace CarLoan.Application.Tests.Lenders;

/// <summary>
/// A lender's settings file must state every setting, and nothing else: a misspelled or
/// missing key must stop the lender loading rather than leave a setting at 0.
/// </summary>
public class LenderSettingsReaderTests
{
    private const string ValidJson = """
        {
          "name": "Test lender",
          "minAmount": 750000,
          "maxAmount": 30000000,
          "minPeriod": 6,
          "minDownPayment": 150000,
          "maxLoanRatio": 90,
          "periodLimits": {
            "usedCarLoanRatioThreshold": 80,
            "maximumLoanPeriodMonths": 84,
            "usedCarMaximumLoanPeriodMonths": 72
          },
          "carAgeLimits": {
            "loanRatioThreshold": 80,
            "maximumCombinedYearsAboveThreshold": 12,
            "maximumCombinedYearsWithinThreshold": 20
          },
          "generalRateTiers": [
            { "maximumFinancingRatio": 90, "interestRate": 12.45 }
          ],
          "greenRateTiers": [
            { "maximumFinancingRatio": 90, "interestRate": 11.75 }
          ],
          "feeSettings": {
            "tiers": [
              { "maximumContractMonths": 84, "feeRate": 3.20 }
            ],
            "minimumFee": 18000,
            "greenFeeDiscountPercentage": 50,
            "plugInHybridRateDiscount": 1.00,
            "minimumContractMonths": 1
          },
          "registrationFee": 1500,
          "paymentFee": 120
        }
        """;

    private static LenderSettings Read(string json) => Read<LenderSettings>(json);

    private static TSettings Read<TSettings>(string json) =>
        LenderSettingsReader.Read<TSettings>(new MemoryStream(Encoding.UTF8.GetBytes(json)), "test.json");

    // A settings type with a value worked out from its settings, as a Domain record may grow one.
    private sealed record WithComputedProperty(int Months)
    {
        public int Years => Months / 12;
    }

    private sealed record WithSettableProperty(int Months)
    {
        public int Extra { get; init; }
    }

    private sealed record WithTwoConstructors(int Months)
    {
        public WithTwoConstructors() : this(12) { }
    }

    // A settings type whose one setting is also its first, read by one test only: the reader
    // checks a type once per run, so a type an earlier test read would already be checked.
    private sealed record WithOneSetting(int MaximumContractMonths);

    // A settings type with one setting its setter fills rather than its constructor, read by one
    // test only for the same reason.
    private sealed record WithSettableSetting(int MinimumContractMonths)
    {
        public decimal MinimumFee { get; init; }
    }

    // A settings type that holds its fee bands in a List, read by one test only for the same reason:
    // no other settings type has a List<FeeTier>, so this test is the one that has it checked.
    private sealed record WithFeeTierList(List<FeeTier> Tiers);

    [Fact]
    public void Read_ReturnsEverySetting_WhenEveryKeyPresent()
    {
        var expected = new LenderSettings(
            "Test lender", 750_000m, 30_000_000m, 6, 150_000m, 90m,
            new LoanPeriodLimits(80m, 84, 72),
            new CarAgeLimits(80m, 12, 20),
            [new RateTier(90m, 12.45m)],
            [new RateTier(90m, 11.75m)],
            new OriginationFeeSettings([new FeeTier(84, 3.20m)], 18_000m, 50m, 1.00m, 1),
            1_500m,
            120m);

        Read(ValidJson).Should().BeEquivalentTo(expected);
    }

    [Fact]
    public void Read_ThrowsInvalidOperationException_WhenJsonIsNull()
    {
        Assert.Throws<InvalidOperationException>(() => Read("null"));
    }

    [Theory]
    [InlineData("\"minDownPayment\": 150000,", "\"minDownPaymnt\": 150000,")]
    [InlineData("\"minimumFee\": 18000,", "\"minimumFe\": 18000,")]
    public void Read_ThrowsJsonException_WhenKeyIsMisspelled(string key, string misspelled)
    {
        Assert.ThrowsAny<JsonException>(() => Read(ValidJson.Replace(key, misspelled)));
    }

    [Theory]
    [InlineData("\"minDownPayment\": 150000,")]
    [InlineData("\"minimumFee\": 18000,")]
    public void Read_ThrowsJsonException_WhenKeyIsMissing(string key)
    {
        Assert.ThrowsAny<JsonException>(() => Read(ValidJson.Replace(key, "")));
    }

    [Fact]
    public void Read_ReadsEverySetting_WhenTypeHasComputedProperty()
    {
        // A computed property is not a setting: the file need not, and may not, state it.
        Read<WithComputedProperty>("{ \"months\": 24 }").Should().Be(new WithComputedProperty(24));
    }

    [Fact]
    public void Read_ThrowsJsonException_WhenKeyNamesComputedProperty()
    {
        // Accepting the key would throw its value away without a word.
        Assert.ThrowsAny<JsonException>(() => Read<WithComputedProperty>("{ \"months\": 24, \"years\": 2 }"));
    }

    [Fact]
    public void Read_ThrowsJsonException_WhenSettablePropertyIsMissing()
    {
        Assert.ThrowsAny<JsonException>(() => Read<WithSettableProperty>("{ \"months\": 24 }"));
    }

    [Fact]
    public void Read_ReturnsSettingFromFile_WhenSetterFillsIt()
    {
        // docs/architecture.md: a lender's settings live in its JSON file and reach the engine
        // through LenderSettingsReader. A setting a setter fills is still a setting: F4's minimum
        // fee of 18,000 kr. (lykill.md §6.1), stated in the file, must load as 18,000, not as 0.
        Read<WithSettableSetting>("{ \"minimumContractMonths\": 1, \"minimumFee\": 18000 }")
            .Should().Be(new WithSettableSetting(1) { MinimumFee = 18_000m });
    }

    [Fact]
    public void Read_ThrowsJsonException_WhenFirstSettingIsMissing()
    {
        // docs/architecture.md: LenderSettingsReader "refuses a file with a missing or unknown key",
        // wherever the key sits. The first setting of an object is a real one: lykill.json's "name"
        // (the contract's LenderName) or a fee tier's "maximumContractMonths" (the top edge of
        // FR1-FR6, lykill.md §6). Loaded without its key it would be 0 or null without a word.
        Assert.ThrowsAny<JsonException>(() => Read<WithOneSetting>("{ }"));
    }

    [Fact]
    public void Read_ReturnsEveryFeeTier_WhenBandsAreHeldInList()
    {
        // docs/architecture.md: LenderSettingsReader reads a lender's settings file and refuses only
        // a missing or unknown key. A list of bands is not a settings type: it has no keys, so the
        // one-public-constructor rule for settings types is not one it has to meet. (Text and amounts,
        // such as Lykill's name and A1's 750,000 kr., are not settings types either, but the reader
        // checks them once per run, so only a type no other test reads shows the check.)
        // Bands from lykill.md §6: FR1 runs to 23 months at 1.80%, FR6 to 84 months at 3.20%.
        const string json = """
            {
              "tiers": [
                { "maximumContractMonths": 23, "feeRate": 1.80 },
                { "maximumContractMonths": 84, "feeRate": 3.20 }
              ]
            }
            """;

        Read<WithFeeTierList>(json).Tiers.Should().BeEquivalentTo(new[] { new FeeTier(23, 1.80m), new FeeTier(84, 3.20m) });
    }

    [Fact]
    public void Read_ThrowsInvalidOperationException_WhenTypeHasMoreThanOnePublicConstructor()
    {
        // Which constructor fills the type decides which keys are settings; with two, that is a guess.
        Assert.Throws<InvalidOperationException>(() => Read<WithTwoConstructors>("{ \"months\": 24 }"));
    }

    [Fact]
    public void Read_ThrowsJsonException_WhenKeyIsUnknown()
    {
        var withExtraKey = ValidJson.Replace("\"minimumFee\": 18000,", "\"minimumFee\": 18000, \"maximumFee\": 90000,");

        Assert.ThrowsAny<JsonException>(() => Read(withExtraKey));
    }
}
