using System.Text;
using System.Text.Json;
using CarLoan.Application.Lenders;
using CarLoan.Domain.Fees;
using CarLoan.Domain.Providers;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests.Lenders;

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

    private sealed record WithOneSetting(int MaximumContractMonths);

    private sealed record WithSettableSetting(int MinimumContractMonths)
    {
        public decimal MinimumFee { get; init; }
    }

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
        Read<WithComputedProperty>("{ \"months\": 24 }").Should().Be(new WithComputedProperty(24));
    }

    [Fact]
    public void Read_ThrowsJsonException_WhenKeyNamesComputedProperty()
    {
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
        Read<WithSettableSetting>("{ \"minimumContractMonths\": 1, \"minimumFee\": 18000 }")
            .Should().Be(new WithSettableSetting(1) { MinimumFee = 18_000m });
    }

    [Fact]
    public void Read_ThrowsJsonException_WhenFirstSettingIsMissing()
    {
        Assert.ThrowsAny<JsonException>(() => Read<WithOneSetting>("{ }"));
    }

    [Fact]
    public void Read_ReturnsEveryFeeTier_WhenBandsAreHeldInList()
    {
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
        Assert.Throws<InvalidOperationException>(() => Read<WithTwoConstructors>("{ \"months\": 24 }"));
    }

    [Fact]
    public void Read_ThrowsJsonException_WhenKeyIsUnknown()
    {
        var withExtraKey = ValidJson.Replace("\"minimumFee\": 18000,", "\"minimumFee\": 18000, \"maximumFee\": 90000,");

        Assert.ThrowsAny<JsonException>(() => Read(withExtraKey));
    }
}
