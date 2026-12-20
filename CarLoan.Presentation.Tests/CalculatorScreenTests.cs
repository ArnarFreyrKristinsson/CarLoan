using CarLoan.Application.Requests;
using FluentAssertions;
using static CarLoan.Presentation.Tests.Screens;

namespace CarLoan.Presentation.Tests;

public class CalculatorScreenTests
{
    [Fact]
    public void Constructor_StartsOnCompleteAllowedLoan_WhenScreenFirstLoads()
    {
        var screen = Starting();

        screen.Category.Should().Be(RequestedVehicleCategory.ElectricOrHydrogen);
        screen.Condition.Should().Be(RequestedCarCondition.New);
        screen.Price.Should().Be(5_000_000m);
        screen.DownPayment.Should().Be(1_000_000m);
        screen.Term.Should().Be(60m);
        screen.Results.State.Should().Be(PaymentState.Available);
    }

    [Fact]
    public void Constructor_ShowsNoRuleMessage_WhenScreenFirstLoads() =>
        Starting().Results.RuleMessages.Should().BeEmpty();

    [Fact]
    public void Constructor_Throws_WhenNoEngine() =>
        FluentActions.Invoking(() => new CalculatorScreen(null!)).Should().Throw<ArgumentNullException>();

    [Fact]
    public void Results_ShowsReferencePayment_WhenReferenceExampleEntered()
    {
        var results = ReferenceExample().Results;

        results.MonthlyPayment.Should().Be("69.624 kr.");
        results.TotalInterest.Should().Be("1.772.872 kr.");
    }

    [Fact]
    public void ChooseCategory_UpdatesResults_WhenVehicleTypeChanges()
    {
        var screen = ReferenceExample();

        screen.ChooseCategory(RequestedVehicleCategory.PlugInHybrid);

        screen.Category.Should().Be(RequestedVehicleCategory.PlugInHybrid);
        screen.Results.Figures.Should().ContainEquivalentOf(new { Kind = FigureKind.InterestRate, Value = "11,65%" });
        screen.Results.Figures.Should().ContainEquivalentOf(new { Kind = FigureKind.OriginationFeeRate, Value = "2,20%" });
    }

    [Fact]
    public void ShowsCarAge_IsTrue_WhenUsedSelected() =>
        With(condition: RequestedCarCondition.Used, carAge: 5).ShowsCarAge.Should().BeTrue();

    [Fact]
    public void ShowsCarAge_IsFalse_WhenNewSelected() =>
        Starting().ShowsCarAge.Should().BeFalse();

    [Fact]
    public void ChooseCondition_DoesNotCheckCarAge_WhenNewSelected()
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: 30, term: 84);

        screen.ChooseCondition(RequestedCarCondition.New);

        screen.Results.State.Should().Be(PaymentState.Available);
        screen.Results.RuleMessages.Should().BeEmpty();
    }

    [Fact]
    public void ChooseCondition_NeedsNoCarAge_WhenNewSelected()
    {
        var screen = Starting();
        screen.ChooseCondition(RequestedCarCondition.Used);

        screen.ChooseCondition(RequestedCarCondition.New);

        screen.Results.State.Should().Be(PaymentState.Available);
    }

    [Fact]
    public void ChooseCondition_RestoresCarAge_WhenSwitchedFromUsedToNewAndBack()
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: 7);
        screen.ChooseCondition(RequestedCarCondition.New);

        screen.ChooseCondition(RequestedCarCondition.Used);

        screen.CarAge.Should().Be(7m);
        screen.Results.State.Should().Be(PaymentState.Available);
    }

    [Theory]
    [InlineData(5, 13, PaymentState.Available)]
    [InlineData(5, 14, PaymentState.NotOnTheseTerms)]
    [InlineData(15, 13, PaymentState.Available)]
    public void CommitCarAge_UpdatesResults_WhenCarAgeCrossesUsedCarLimit(int startingAge, int committedAge, PaymentState expected)
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: startingAge, price: 5_000_000, downPayment: 1_000_000, term: 84);

        screen.CommitCarAge(Slid(committedAge));

        screen.Results.State.Should().Be(expected);
        MessageKind[] expectedKinds = expected == PaymentState.Available ? [] : [MessageKind.CarAgeAllowsShorterTerm];
        screen.Results.RuleMessages.Select(message => message.Kind).Should().Equal(expectedKinds);
    }

    [Fact]
    public void ChooseCondition_AsksForCarAge_WhenUsedSelectedFirstTime()
    {
        var screen = Starting();

        screen.ChooseCondition(RequestedCarCondition.Used);

        screen.CarAge.Should().BeNull();
        screen.Results.State.Should().Be(PaymentState.AwaitingInput);
        screen.Results.Prompt!.Kind.Should().Be(MessageKind.EnterCarAge);
    }

    [Theory]
    [InlineData(1_000_000, 60)]
    [InlineData(null, null)]
    public void Results_AsksForPrice_WhenPriceEmpty(int? downPayment, int? term) =>
        AwaitingPrompt(With(price: null, downPayment: downPayment, term: term)).Should().Be(MessageKind.EnterPrice);

    [Theory]
    [InlineData(60)]
    [InlineData(null)]
    public void Results_AsksForDownPayment_WhenDownPaymentEmpty(int? term) =>
        AwaitingPrompt(With(downPayment: null, term: term)).Should().Be(MessageKind.EnterDownPayment);

    [Fact]
    public void Results_AsksForTerm_WhenTermEmpty() =>
        AwaitingPrompt(With(term: null)).Should().Be(MessageKind.EnterTerm);

    [Fact]
    public void Results_AsksForCarAgeFirst_WhenSeveralFieldsEmpty() =>
        AwaitingPrompt(With(condition: RequestedCarCondition.Used, carAge: null, price: null, downPayment: null, term: null))
            .Should().Be(MessageKind.EnterCarAge);

    [Fact]
    public void Results_ShowsMessageForEveryFailedRule_WhenSeveralRulesFail()
    {
        var results = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 84).Results;

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().BeEquivalentTo(
        [
            (MessageKind.TermAboveUsedCarMaximum, InputField.Term),
            (MessageKind.CarAgeAllowsShorterTerm, InputField.Term)
        ]);
    }

    [Theory]
    [InlineData(1_000_000, 500_000, 60, MessageKind.LoanAmountBelowMinimum, InputField.DownPayment)]
    [InlineData(40_000_000, 5_000_000, 60, MessageKind.LoanAmountAboveMaximum, InputField.DownPayment)]
    [InlineData(1_000_000, 100_000, 60, MessageKind.DownPaymentBelowMinimum, InputField.DownPayment)]
    [InlineData(5_000_000, 1_000_000, 3, MessageKind.TermBelowMinimum, InputField.Term)]
    [InlineData(5_000_000, 400_000, 60, MessageKind.FinancingRatioAboveMaximum, InputField.DownPayment)]
    [InlineData(5_000_000, 1_000_000, 85, MessageKind.TermAboveMaximum, InputField.Term)]
    public void Results_ShowsRuleMessageBesideInputThatFixesIt_WhenOneRuleFails(
        decimal price, decimal downPayment, decimal term, MessageKind expectedKind, InputField expectedField)
    {
        var results = With(price: price, downPayment: downPayment, term: term).Results;

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().Equal((expectedKind, expectedField));
    }

    [Theory]
    [InlineData(1_000_000, 500_000, 60, "750.000 kr.")]
    [InlineData(40_000_000, 5_000_000, 60, "30.000.000 kr.")]
    [InlineData(1_000_000, 100_000, 60, "150.000 kr.")]
    [InlineData(5_000_000, 1_000_000, 3, "6 mánuðir")]
    [InlineData(5_000_000, 400_000, 60, "90%")]
    [InlineData(5_000_000, 1_000_000, 85, "84 mánuðir")]
    public void Results_StatesLimitThatApplies_WhenOneRuleFails(decimal price, decimal downPayment, decimal term, string expected)
    {
        var message = With(price: price, downPayment: downPayment, term: term).Results.RuleMessages.Single();

        (message.Limit, message.Basis).Should().Be((expected, (string?)null));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_StatesUsedCarTermLimit_WhenUsedCarFinancedAboveEightyPercentPastIt() =>
        With(condition: RequestedCarCondition.Used, carAge: 2, price: 5_000_000, downPayment: 750_000, term: 84).Results.RuleMessages
            .Select(message => (message.Kind, message.Limit)).Should().Equal((MessageKind.TermAboveUsedCarMaximum, "72 mánuðir"));

    [Fact]
    public void Results_StatesLongestTermCarAgeAllows_WhenCarAgeAndTermTooLong() =>
        With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 84).Results.RuleMessages
            .Select(message => (message.Kind, message.Limit)).Should().BeEquivalentTo(
            [
                (MessageKind.TermAboveUsedCarMaximum, "72 mánuðir"),
                (MessageKind.CarAgeAllowsShorterTerm, "48 mánuði")
            ]);

    [Fact]
    public void Results_StatesFigureEachLimitFollowsFrom_WhenCarAgeAndTermTooLong()
    {
        var messages = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 84).Results.RuleMessages;

        messages.Select(message => (message.Kind, message.Limit, message.Basis)).Should().BeEquivalentTo(
        [
            (MessageKind.TermAboveUsedCarMaximum, "72 mánuðir", "80%"),
            (MessageKind.CarAgeAllowsShorterTerm, "48 mánuði", "12 ár")
        ]);
        messages.Should().AllSatisfy(StatesItsFigures);
    }

    [Fact]
    public void Results_StatesUsedCarTermLimit_WhenUsedCarFinancedAboveEightyPercentPastGeneralLimit()
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: 2, price: 5_000_000, downPayment: 750_000, term: 85);

        var message = screen.Results.RuleMessages.Single();

        (message.Kind, message.Field, message.Limit, message.Basis).Should().Be(
            (MessageKind.TermAboveUsedCarMaximum, InputField.Term, "72 mánuðir", "80%"));
        StatesItsFigures(message);
        screen.TermMarker!.Value.Should().Be(72m);
    }

    [Fact]
    public void Results_StatesTermLowerFinancingAllows_WhenCarAgeShortensTermAboveThreshold()
    {
        var message = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 60)
            .Results.RuleMessages.Single();

        (message.Kind, message.Field, message.Limit, message.Basis, message.Threshold, message.TermWithinThreshold).Should().Be(
            (MessageKind.CarAgeAllowsShorterTerm, InputField.Term, "48 mánuði", "12 ár", "80%", "84 mánuði"));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_StatesNoLowerFinancingTerm_WhenCarAgeShortensTermAtThresholdOrBelow()
    {
        var message = With(condition: RequestedCarCondition.Used, carAge: 15, price: 5_000_000, downPayment: 1_000_000, term: 84)
            .Results.RuleMessages.Single();

        (message.Kind, message.Limit, message.Basis, message.Threshold, message.TermWithinThreshold).Should().Be(
            (MessageKind.CarAgeAllowsShorterTerm, "60 mánuði", "20 ár", (string?)null, (string?)null));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_PointsToDownPayment_WhenCarAllowsTermOnlyAtLowerFinancing()
    {
        var results = With(condition: RequestedCarCondition.Used, carAge: 15, price: 5_000_000, downPayment: 750_000, term: 12).Results;

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().Equal(
            (MessageKind.CarAgeAllowsTermAtLowerFinancing, InputField.DownPayment));
    }

    [Fact]
    public void Results_StatesTermWithinThreshold_WhenCarAllowsTermOnlyAtLowerFinancing()
    {
        var message = With(condition: RequestedCarCondition.Used, carAge: 15, price: 5_000_000, downPayment: 750_000, term: 12)
            .Results.RuleMessages.Single();

        (message.Limit, message.Basis, message.Threshold, message.TermWithinThreshold).Should().Be(
            ("12 ár", (string?)null, "80%", "60 mánuði"));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_SaysNoTermAtAnyFinancingBesideCarAge_WhenCarTooOldEvenAtThreshold()
    {
        var message = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 750_000, term: 12)
            .Results.RuleMessages.Single();

        (message.Kind, message.Field, message.Limit, message.Threshold, message.TermWithinThreshold).Should().Be(
            (MessageKind.CarAgeAllowsNoTermAtAnyFinancing, InputField.CarAge, "12 ár", "80%", (string?)null));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_StatesLimitWithinThreshold_WhenCarTooOldEvenAtThreshold()
    {
        var message = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 750_000, term: 12)
            .Results.RuleMessages.Single();

        message.LimitWithinThreshold.Should().Be("20 ár");
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_StatesNoLimitWithinThreshold_WhenLowerFinancingOpensTerm() =>
        With(condition: RequestedCarCondition.Used, carAge: 15, price: 5_000_000, downPayment: 750_000, term: 12)
            .Results.RuleMessages.Single().LimitWithinThreshold.Should().BeNull();

    [Fact]
    public void Results_SendsTermMessageToDownPayment_WhenUsedCarTermFailsAndCarAllowsTermOnlyAtLowerFinancing()
    {
        var results = With(condition: RequestedCarCondition.Used, carAge: 15, price: 5_000_000, downPayment: 750_000, term: 84).Results;
        var message = results.RuleMessages.Single(message => message.Kind == MessageKind.TermAboveUsedCarMaximumWithNoTermLeft);

        (message.Field, message.Limit, message.Basis).Should().Be((InputField.DownPayment, "72 mánuðir", "80%"));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_SendsTermMessageToCarAge_WhenUsedCarTermFailsAndCarTooOldEvenAtThreshold()
    {
        var results = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 750_000, term: 84).Results;

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().BeEquivalentTo(
            [(MessageKind.TermAboveUsedCarMaximumWithNoTermForCar, InputField.CarAge), (MessageKind.CarAgeAllowsNoTermAtAnyFinancing, InputField.CarAge)]);
    }

    [Fact]
    public void Results_StatesUsedCarTermLimit_WhenUsedCarTermFailsAndCarTooOldEvenAtThreshold()
    {
        var message = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 750_000, term: 84)
            .Results.RuleMessages.Single(message => message.Kind == MessageKind.TermAboveUsedCarMaximumWithNoTermForCar);

        (message.Limit, message.Basis).Should().Be(("72 mánuðir", "80%"));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_SendsGeneralTermMessageToCarAge_WhenTermPastGeneralLimitAndCarTooOldAtAnyFinancing()
    {
        var results = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 2_500_000, term: 85).Results;
        var message = results.RuleMessages.Single(message => message.Kind == MessageKind.TermAboveMaximumWithNoTermForCar);

        (message.Field, message.Limit).Should().Be((InputField.CarAge, "84 mánuðir"));
        StatesItsFigures(message);
    }

    [Theory]
    [InlineData(2_500_000)]
    [InlineData(750_000)]
    public void Results_SendsMinimumTermMessageToCarAge_WhenTermBelowMinimumAndCarTooOldAtAnyFinancing(decimal downPayment)
    {
        var results = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: downPayment, term: 3).Results;
        var message = results.RuleMessages.Single(message => message.Kind == MessageKind.TermBelowMinimumWithNoTermForCar);

        (message.Field, message.Limit).Should().Be((InputField.CarAge, "6 mánuðir"));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_KeepsMinimumTermMessageBesideTerm_WhenCarAllowsTermOnlyAtLowerFinancing()
    {
        var results = With(condition: RequestedCarCondition.Used, carAge: 15, price: 5_000_000, downPayment: 750_000, term: 3).Results;

        results.RuleMessages.Should().ContainSingle(message => message.Kind == MessageKind.TermBelowMinimum && message.Field == InputField.Term);
    }

    public static TheoryData<int, decimal, decimal> UsedCarCases()
    {
        var cases = new TheoryData<int, decimal, decimal>();
        foreach (int carAge in new[] { 8, 12, 15, 20 })
            foreach (decimal downPayment in new[] { 750_000m, 1_000_000m, 2_500_000m })
                foreach (decimal term in new[] { 3m, 12m, 84m, 85m })
                    cases.Add(carAge, downPayment, term);
        return cases;
    }

    [Theory]
    [MemberData(nameof(UsedCarCases))]
    public void Results_AgreesWithCarAgeMessage_WhenTermMessageLeavesTerm(int carAge, decimal downPayment, decimal term)
    {
        var kinds = With(condition: RequestedCarCondition.Used, carAge: carAge, price: 5_000_000, downPayment: downPayment, term: term)
            .Results.RuleMessages.Select(message => message.Kind).ToList();

        bool termToDownPayment = kinds.Contains(MessageKind.TermAboveUsedCarMaximumWithNoTermLeft);
        bool termToCarAge = kinds.Any(kind => kind is MessageKind.TermBelowMinimumWithNoTermForCar
            or MessageKind.TermAboveMaximumWithNoTermForCar or MessageKind.TermAboveUsedCarMaximumWithNoTermForCar);

        (!termToDownPayment || kinds.Contains(MessageKind.CarAgeAllowsTermAtLowerFinancing)).Should().BeTrue();
        (!termToCarAge || kinds.Any(kind => kind is MessageKind.CarAgeAllowsNoTerm or MessageKind.CarAgeAllowsNoTermAtAnyFinancing)).Should().BeTrue();
    }

    [Theory]
    [InlineData(2_500_000, 3)]
    [InlineData(2_500_000, 12)]
    [InlineData(2_500_000, 84)]
    [InlineData(2_500_000, 85)]
    [InlineData(750_000, 3)]
    [InlineData(750_000, 12)]
    [InlineData(750_000, 84)]
    [InlineData(750_000, 85)]
    public void Results_ShowsEveryRuleMessageBesideCarAge_WhenCarTooOldAtAnyFinancing(decimal downPayment, decimal term) =>
        With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: downPayment, term: term)
            .Results.RuleMessages.Should().NotBeEmpty().And.OnlyContain(message => message.Field == InputField.CarAge);

    [Fact]
    public void Results_StatesCombinedAgeLimit_WhenCarReachesAgeLimitAlone()
    {
        var message = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 2_500_000, term: 12).Results.RuleMessages.Single();

        (message.Limit, message.Basis).Should().Be(("20 ár", (string?)null));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_SaysNoTermIsPossibleBesideCarAge_WhenCarReachesAgeLimitAlone()
    {
        var results = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 2_500_000, term: 12).Results;

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().Equal((MessageKind.CarAgeAllowsNoTerm, InputField.CarAge));
    }

    [Fact]
    public void CommitTerm_RemovesMessageAndRestoresNormalState_WhenRulePassesAgain()
    {
        var screen = With(term: 3);

        screen.CommitTerm(Slid(60));

        screen.Results.RuleMessages.Should().BeEmpty();
        screen.Results.State.Should().Be(PaymentState.Available);
    }

    [Fact]
    public void Results_ShowsPaymentMuted_WhenRuleFailsButPaymentCanBeCalculated()
    {
        var results = With(term: 3).Results;

        results.State.Should().Be(PaymentState.NotOnTheseTerms);
        results.MonthlyPayment.Should().NotBeNull();
        results.TotalInterest.Should().NotBe("—");
    }

    [Fact]
    public void Results_SaysThereIsNoRate_WhenFinancingAboveNinetyPercent()
    {
        var results = With(downPayment: 400_000).Results;

        results.State.Should().Be(PaymentState.CannotBeCalculated);
        results.MonthlyPayment.Should().BeNull();
        results.TotalInterest.Should().Be("—");
        results.Reasons.Select(reason => (reason.Kind, reason.Field)).Should().Equal((MessageKind.NoInterestRate, InputField.DownPayment));
    }

    [Fact]
    public void Results_SaysLongestTermOffered_WhenTermOverEightyFourMonths()
    {
        var results = With(term: 85).Results;

        results.State.Should().Be(PaymentState.CannotBeCalculated);
        results.Reasons.Select(reason => (reason.Kind, reason.Field)).Should().Equal((MessageKind.NoOriginationFee, InputField.Term));
    }

    [Theory]
    [InlineData(400_000, 60, MessageKind.NoInterestRate, "90%")]
    [InlineData(1_000_000, 85, MessageKind.NoOriginationFee, "84 mánaða")]
    public void Results_StatesLimitPricesStopAt_WhenTermsHaveNoPrice(decimal downPayment, decimal term, MessageKind kind, string expected)
    {
        var reasons = With(downPayment: downPayment, term: term).Results.Reasons;

        reasons.Select(reason => (reason.Kind, reason.Limit, reason.Basis)).Should().Equal((kind, expected, null));
        reasons.Should().AllSatisfy(StatesItsFigures);
    }

    [Fact]
    public void Results_GivesBothReasons_WhenNoRateAndNoFee() =>
        With(downPayment: 400_000, term: 85).Results.Reasons.Select(reason => reason.Kind)
            .Should().BeEquivalentTo([MessageKind.NoInterestRate, MessageKind.NoOriginationFee]);

    [Fact]
    public void Results_SaysThereIsNoLoan_WhenDownPaymentCoversPrice()
    {
        var results = With(downPayment: 5_000_000).Results;

        results.State.Should().Be(PaymentState.CannotBeCalculated);
        results.MonthlyPayment.Should().BeNull();
        results.TotalInterest.Should().Be("—");
        results.Reasons.Select(reason => (reason.Kind, reason.Field)).Should().Equal((MessageKind.NoLoan, InputField.DownPayment));
        results.InputErrorFor(InputField.DownPayment).Should().BeNull();
    }

    [Theory]
    [InlineData(0, 60, InputField.PurchasePrice, MessageKind.PriceNotPositive)]
    [InlineData(1_000_000_000_001, 60, InputField.PurchasePrice, MessageKind.PriceTooLarge)]
    [InlineData(5_000_000, 0, InputField.Term, MessageKind.TermNotPositive)]
    [InlineData(5_000_000, 1_201, InputField.Term, MessageKind.TermTooLarge)]
    public void Results_ShowsInputErrorBesideItsField_WhenValueIsOutOfEngineBounds(decimal price, decimal term, InputField field, MessageKind expected)
    {
        var results = With(price: price, downPayment: 0, term: term).Results;

        results.State.Should().Be(PaymentState.CannotBeCalculated);
        results.InputErrorFor(field)!.Kind.Should().Be(expected);
        results.Reasons.Select(reason => (reason.Kind, reason.Field)).Should().Equal((expected, InputField.None));
    }

    [Theory]
    [InlineData(0, 60, InputField.PurchasePrice, "0 kr.")]
    [InlineData(5_000_000, 0, InputField.Term, "0 mánuðir")]
    public void Results_StatesLowestValueRuledOut_WhenValueIsNotPositive(decimal price, decimal term, InputField field, string expected)
    {
        var error = With(price: price, downPayment: 0, term: term).Results.InputErrorFor(field)!;

        (error.Limit, error.Basis).Should().Be((expected, null));
        StatesItsFigures(error);
    }

    [Fact]
    public void Results_ShowsNoInputError_WhenRequestIsWellFormed() =>
        Starting().Results.InputErrorFor(InputField.PurchasePrice).Should().BeNull();

    [Theory]
    [InlineData(RequestedVehicleCategory.PlugInHybrid)]
    [InlineData(RequestedVehicleCategory.ElectricOrHydrogen)]
    public void Results_ShowsAmountSaved_WhenVehicleHasFeeDiscount(RequestedVehicleCategory category) =>
        With(category: category).Results.Figures.Select(row => row.Kind).Should().Contain(FigureKind.AmountSaved);

    [Fact]
    public void Results_ShowsNoAmountSaved_WhenPetrolOrDiesel() =>
        With(category: RequestedVehicleCategory.PetrolOrDiesel).Results.Figures.Select(row => row.Kind).Should().NotContain(FigureKind.AmountSaved);

    [Theory]
    [InlineData(RequestedVehicleCategory.PetrolOrDiesel, false)]
    [InlineData(RequestedVehicleCategory.PlugInHybrid, true)]
    [InlineData(RequestedVehicleCategory.ElectricOrHydrogen, true)]
    public void Results_ShowsAmountSavedOnlyWhenVehicleHasFeeDiscount_WhenFieldEmpty(RequestedVehicleCategory category, bool expected) =>
        With(category: category, term: null).Results.Figures.Any(row => row.Kind == FigureKind.AmountSaved).Should().Be(expected);

    [Fact]
    public void Results_ShowsEveryFigureInReferenceTable_WhenReferenceExampleEntered() =>
        ReferenceExample().Results.Figures.Select(row => (row.Kind, row.Value)).Should().Equal(
            (FigureKind.LoanAmount, "4.000.000 kr."),
            (FigureKind.FinancingRatio, "80,0%"),
            (FigureKind.InterestRate, "10,95%"),
            (FigureKind.OriginationFeeRate, "1,60%"),
            (FigureKind.OriginationFee, "64.000 kr."),
            (FigureKind.AmountSaved, "64.000 kr."),
            (FigureKind.RegistrationFee, "1.500 kr."),
            (FigureKind.Principal, "4.065.500 kr."));

    [Fact]
    public void Results_ShowsDownPaymentShareOfReference_WhenReferenceExampleEntered() =>
        ReferenceExample().DownPaymentShare.Should().Be("20,0%");

    [Fact]
    public void Results_NotesMinimumFee_WhenMinimumRaisedFee()
    {
        var fee = With(price: 2_000_000, downPayment: 1_000_000, term: 84).Results.Figures.Single(row => row.Kind == FigureKind.OriginationFee);

        fee.Value.Should().Be("18.000 kr.");
        fee.Note.Should().NotBeNull();
    }

    [Fact]
    public void Results_NotesNoMinimumFee_WhenFeeAboveMinimum() =>
        ReferenceExample().Results.Figures.Single(row => row.Kind == FigureKind.OriginationFee).Note.Should().BeNull();

    [Fact]
    public void Results_ShowsNoAmountForAnyFigure_WhenDownPaymentCoversPrice() =>
        With(downPayment: 5_000_000).Results.Figures.Select(row => row.Value).Should().AllBe("—");

    [Fact]
    public void Results_ShowsRegistrationFeeButNoPrincipal_WhenTermHasNoOriginationFee()
    {
        var figures = With(term: 85).Results.Figures;

        figures.Single(row => row.Kind == FigureKind.Principal).Value.Should().Be("—");
        figures.Single(row => row.Kind == FigureKind.RegistrationFee).Value.Should().Be("1.500 kr.");
    }

    [Fact]
    public void Results_ShowsNoRegistrationFeeOrPrincipal_WhenTermIsInputError()
    {
        var figures = With(term: 1_201).Results.Figures;

        figures.Single(row => row.Kind == FigureKind.Principal).Value.Should().Be("—");
        figures.Single(row => row.Kind == FigureKind.RegistrationFee).Value.Should().Be("—");
    }

    [Fact]
    public void Results_ShowsEveryFigureRowWithoutAmount_WhenFieldEmpty() =>
        With(term: null).Results.Figures.Select(row => (row.Kind, row.Value)).Should().Equal(
            (FigureKind.LoanAmount, "—"),
            (FigureKind.FinancingRatio, "—"),
            (FigureKind.InterestRate, "—"),
            (FigureKind.OriginationFeeRate, "—"),
            (FigureKind.OriginationFee, "—"),
            (FigureKind.AmountSaved, "—"),
            (FigureKind.RegistrationFee, "—"),
            (FigureKind.Principal, "—"));

    [Fact]
    public void Results_NotesPaymentFee_WhenPaymentShown() =>
        Starting().Results.PaymentFeeNote.Should().NotBeNull();

    [Fact]
    public void Results_NotesPaymentFee_WhenPaymentShownMuted() =>
        With(term: 3).Results.PaymentFeeNote.Should().NotBeNull();

    [Fact]
    public void Results_NotesNoPaymentFee_WhenNoPaymentShown() =>
        With(term: 85).Results.PaymentFeeNote.Should().BeNull();

    [Fact]
    public void Results_NotesPaymentFeeAmount_WhenPaymentShown() =>
        Starting().Results.PaymentFeeNote.Should().Contain("120 kr.");

    [Fact]
    public void Results_ShowsPaymentFeeOfReference_WhenReferenceExampleEntered() =>
        ReferenceExample().Results.PaymentFee.Should().Be("120 kr.");

    [Fact]
    public void Results_ShowsPaymentFee_WhenPaymentShownMuted() =>
        With(term: 3).Results.PaymentFee.Should().Be("120 kr.");

    [Fact]
    public void Results_ShowsNoPaymentFee_WhenNoPaymentShown() =>
        With(term: 85).Results.PaymentFee.Should().BeNull();

    [Fact]
    public void Results_SaysLoanMeetsRules_WhenScreenFirstLoads() =>
        Starting().Results.Status!.Kind.Should().Be(StatusKind.MeetsLenderRules);

    [Fact]
    public void Results_SaysNotOnTheseTerms_WhenRuleFailsButPaymentCanBeCalculated() =>
        With(term: 3).Results.Status!.Kind.Should().Be(StatusKind.NotOnTheseTerms);

    [Fact]
    public void Results_ShowsNoStatus_WhenNoPaymentShown() =>
        With(term: 85).Results.Status.Should().BeNull();

    [Fact]
    public void DownPaymentShare_StaysShown_WhenAnotherFieldEmpty() =>
        With(term: null).DownPaymentShare.Should().Be("20,0%");

    [Fact]
    public void DownPaymentShare_IsNone_WhenDownPaymentEmpty() =>
        With(downPayment: null).DownPaymentShare.Should().Be("0,0%");

    [Fact]
    public void DownPaymentShare_IsWholePrice_WhenDownPaymentEqualsPrice() =>
        With(downPayment: 5_000_000).DownPaymentShare.Should().Be("100,0%");

    [Fact]
    public void DownPaymentShare_RoundsDown_WhenShareHasMoreDecimals() =>
        With(price: 3_000_000, downPayment: 1_000_000).DownPaymentShare.Should().Be("33,3%");

    [Fact]
    public void DownPaymentShare_IsNotShown_WhenPriceEmpty() =>
        With(price: null).DownPaymentShare.Should().BeNull();

    [Fact]
    public void DownPaymentShare_IsNotShown_WhenDownPaymentAbovePrice()
    {
        var screen = Starting();

        screen.CommitDownPayment(Typed(6_000_000));

        screen.DownPaymentShare.Should().BeNull();
    }

    [Fact]
    public void DownPaymentShareHint_IsShown_WhenShareShown() =>
        Starting().DownPaymentShareHint.Should().NotBeNull();

    [Fact]
    public void DownPaymentShareHint_IsNotShown_WhenNoShare() =>
        With(price: null).DownPaymentShareHint.Should().BeNull();

    [Fact]
    public void DownPaymentShareHint_ShowsShareOfPrice_WhenShareShown() =>
        Starting().DownPaymentShareHint.Should().Contain("20,0%");

    [Fact]
    public void DownPaymentShareHint_ShowsShareRoundedDown_WhenShareHasMoreDecimals() =>
        With(price: 3_000_000, downPayment: 1_000_000).DownPaymentShareHint.Should().Contain("33,3%");

    [Fact]
    public void Results_ShowsFinancingRatioRoundedUp_WhenRatioHasMoreDecimals() =>
        With(price: 3_000_000, downPayment: 1_000_000).Results.Figures.Single(row => row.Kind == FigureKind.FinancingRatio).Value.Should().Be("66,7%");

    [Fact]
    public void PriceSlider_UsesLenderLimits_WhenScreenLoads() =>
        Starting().PriceSlider.Should().Be(new SliderRange(900_000m, 30_000_000m, 50_000m, IsDisabled: false));

    [Fact]
    public void TermSlider_UsesLenderLimits_WhenScreenLoads() =>
        Starting().TermSlider.Should().Be(new SliderRange(6m, 84m, 1m, IsDisabled: false));

    [Fact]
    public void DownPaymentSlider_FollowsPrice_WhenPriceChanges()
    {
        var screen = Starting();

        screen.CommitPrice(Slid(5_050_000));

        screen.DownPaymentSlider.Should().Be(new SliderRange(150_000m, 4_890_000m, 10_000m, IsDisabled: false));
    }

    [Fact]
    public void CommitPrice_KeepsDownPaymentAndNotice_WhenDownPaymentAboveSliderTopButNotAbovePrice()
    {
        var screen = With(downPayment: 4_850_000);

        var change = screen.CommitPrice(Slid(4_900_000));

        change.Action.Should().Be(NoticeAction.Keep);
        screen.DownPayment.Should().Be(4_850_000m);
        screen.DownPaymentSlider.Maximum.Should().Be(4_750_000m);
    }

    [Fact]
    public void TermMarker_SitsAtLongestAllowedTerm_WhenCarAgeLimitsTerm()
    {
        var marker = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 60).TermMarker;

        marker!.Value.Should().Be(48m);
        marker.Figure.Should().Be("48 mán.");
        marker.Label.Should().Contain(marker.Figure);
    }

    [Fact]
    public void TermMarker_SitsAtLongestAllowedTerm_WhenNoPaymentCanBeCalculated()
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 85);

        screen.Results.State.Should().Be(PaymentState.CannotBeCalculated);
        screen.TermMarker!.Value.Should().Be(48m);
    }

    [Fact]
    public void TermMarker_SitsAtUsedCarLimit_WhenUsedCarFinancedAboveEightyPercent() =>
        With(condition: RequestedCarCondition.Used, carAge: 2, price: 5_000_000, downPayment: 750_000).TermMarker!.Value.Should().Be(72m);

    [Fact]
    public void TermMarker_SitsNearSliderStart_WhenLongestTermIsOneYear() =>
        With(condition: RequestedCarCondition.Used, carAge: 11, price: 5_000_000, downPayment: 750_000, term: 6).TermMarker!.Value.Should().Be(12m);

    [Theory]
    [InlineData(RequestedCarCondition.Used, 8)]
    [InlineData(RequestedCarCondition.New, null)]
    public void TermMarker_IsNotShown_WhenLongestTermIsSliderEnd(RequestedCarCondition condition, int? carAge) =>
        With(condition: condition, carAge: carAge, price: 5_000_000, downPayment: 1_000_000).TermMarker.Should().BeNull();

    [Fact]
    public void TermMarker_IsNotShown_WhenNoTermIsAllowed() =>
        With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 2_500_000, term: 12).TermMarker.Should().BeNull();

    [Fact]
    public void TermMarker_IsNotShown_WhenNoLoanIsEvaluated() =>
        With(term: null).TermMarker.Should().BeNull();

    [Fact]
    public void Results_KeepsTermPastMarker_WhenTermSetPastMarker()
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 60);

        screen.Term.Should().Be(60m);
        screen.Results.RuleMessages.Select(message => message.Kind).Should().Contain(MessageKind.CarAgeAllowsShorterTerm);
    }

    [Fact]
    public void CommitDownPayment_KeepsTerm_WhenOtherInputsChange()
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 70);

        screen.CommitDownPayment(Slid(1_000_000));
        screen.CommitPrice(Slid(6_000_000));
        screen.ChooseCategory(RequestedVehicleCategory.PetrolOrDiesel);

        screen.Term.Should().Be(70m);
    }

    [Fact]
    public void CommitPrice_KeepsTypedPrice_WhenAboveSliderRange()
    {
        var screen = Starting();

        screen.CommitPrice(Left(35_000_000));

        screen.Price.Should().Be(35_000_000m);
        screen.Results.InputErrorFor(InputField.PurchasePrice).Should().BeNull();
    }

    [Fact]
    public void CommitTerm_KeepsTypedTerm_WhenBelowSliderRange()
    {
        var screen = Starting();

        screen.CommitTerm(Left(3));

        screen.Term.Should().Be(3m);
        screen.Results.RuleMessages.Select(message => message.Kind).Should().Equal(MessageKind.TermBelowMinimum);
    }

    [Fact]
    public void CommitDownPayment_KeepsTypedDownPayment_WhenAboveSliderTopButNotAbovePrice()
    {
        var screen = With(price: 5_050_000);

        var change = screen.CommitDownPayment(Left(4_895_000));

        change.Action.Should().Be(NoticeAction.Clear);
        screen.DownPayment.Should().Be(4_895_000m);
    }

    [Fact]
    public void CommitPrice_LowersDownPaymentToPriceWithNotice_WhenPriceBelowDownPayment()
    {
        var screen = With(price: 5_000_000, downPayment: 1_000_000);

        var change = screen.CommitPrice(Slid(900_000));

        screen.DownPayment.Should().Be(900_000m);
        change.Action.Should().Be(NoticeAction.Show);
        change.Notice!.Kind.Should().Be(NoticeKind.DownPaymentLoweredToPrice);
    }

    [Fact]
    public void CommitPrice_RestoresChosenDownPaymentWithNotice_WhenPriceRisesAboveIt()
    {
        var screen = With(price: 5_000_000, downPayment: 1_000_000);
        screen.CommitPrice(Slid(900_000));

        var change = screen.CommitPrice(Slid(5_000_000));

        screen.DownPayment.Should().Be(1_000_000m);
        change.Action.Should().Be(NoticeAction.Show);
        change.Notice!.Kind.Should().Be(NoticeKind.DownPaymentBackToChosen);
    }

    [Fact]
    public void CommitPrice_RaisesDownPaymentWithPriceWithNotice_WhenPriceRisesButStaysBelowChosen()
    {
        var screen = With(price: 5_000_000, downPayment: 1_000_000);
        screen.CommitPrice(Slid(900_000));

        var change = screen.CommitPrice(Slid(950_000));

        screen.DownPayment.Should().Be(950_000m);
        change.Action.Should().Be(NoticeAction.Show);
        change.Notice!.Kind.Should().Be(NoticeKind.DownPaymentRaisedWithPrice);
    }

    [Fact]
    public void CommitPrice_LeavesDownPaymentAndNotice_WhenDownPaymentStillBelowPrice()
    {
        var screen = Starting();

        var change = screen.CommitPrice(Slid(4_000_000));

        change.Action.Should().Be(NoticeAction.Keep);
        screen.DownPayment.Should().Be(1_000_000m);
    }

    [Fact]
    public void CommitPrice_LeavesDownPaymentAndNotice_WhenPriceEqualsDownPayment()
    {
        var screen = Starting();

        var change = screen.CommitPrice(Slid(1_000_000));

        change.Action.Should().Be(NoticeAction.Keep);
        screen.DownPayment.Should().Be(1_000_000m);
    }

    [Fact]
    public void CommitPrice_LeavesDownPaymentUntilUserLeavesField_WhenPriceTypedBelowDownPayment()
    {
        var screen = Starting();

        var change = screen.CommitPrice(Typed(4));

        change.Action.Should().Be(NoticeAction.Keep);
        screen.DownPayment.Should().Be(1_000_000m);
    }

    [Fact]
    public void CommitPrice_LowersDownPaymentToPrice_WhenUserLeavesPriceFieldBelowDownPayment()
    {
        var screen = Starting();
        screen.CommitPrice(Typed(400_000));

        var change = screen.CommitPrice(Left(400_000));

        screen.DownPayment.Should().Be(400_000m);
        change.Action.Should().Be(NoticeAction.Show);
        change.Notice!.Kind.Should().Be(NoticeKind.DownPaymentLoweredToPrice);
    }

    [Fact]
    public void CommitPrice_LeavesDownPayment_WhenPriceEmptied()
    {
        var screen = Starting();

        var change = screen.CommitPrice(Left(null));

        change.Action.Should().Be(NoticeAction.Keep);
        screen.DownPayment.Should().Be(1_000_000m);
    }

    [Fact]
    public void CommitPrice_LeavesEmptyDownPaymentEmpty_WhenPriceChanges()
    {
        var screen = With(downPayment: null);

        var change = screen.CommitPrice(Slid(900_000));

        change.Action.Should().Be(NoticeAction.Keep);
        screen.DownPayment.Should().BeNull();
    }

    [Fact]
    public void CommitDownPayment_KeepsValueAbovePrice_WhileUserIsTyping()
    {
        var screen = Starting();

        var change = screen.CommitDownPayment(Typed(6_000_000));

        change.Action.Should().Be(NoticeAction.Clear);
        screen.DownPayment.Should().Be(6_000_000m);
        screen.Results.Reasons.Select(reason => reason.Kind).Should().Equal(MessageKind.NoLoan);
    }

    [Fact]
    public void CommitDownPayment_LowersToPriceWithNotice_WhenUserLeavesFieldAbovePrice()
    {
        var screen = Starting();

        var change = screen.CommitDownPayment(Left(6_000_000));

        screen.DownPayment.Should().Be(5_000_000m);
        change.Action.Should().Be(NoticeAction.Show);
        change.Notice!.Kind.Should().Be(NoticeKind.DownPaymentLoweredToPrice);
    }

    [Fact]
    public void CommitDownPayment_ClearsNotice_WhenUserSetsDownPaymentAfterScreenChangedIt()
    {
        var screen = Starting();
        screen.CommitPrice(Slid(900_000));

        var change = screen.CommitDownPayment(Slid(500_000));

        change.Action.Should().Be(NoticeAction.Clear);
    }

    [Fact]
    public void CommitDownPayment_KeepsLoweredValueAsChosen_WhenPriceRisesLater()
    {
        var screen = Starting();
        screen.CommitDownPayment(Left(6_000_000));

        screen.CommitPrice(Slid(7_000_000));

        screen.DownPayment.Should().Be(5_000_000m);
    }

    [Fact]
    public void CommitDownPayment_KeepsValueWithoutNotice_WhenUserLeavesFieldAtPrice()
    {
        var screen = Starting();

        var change = screen.CommitDownPayment(Left(5_000_000));

        change.Action.Should().Be(NoticeAction.Clear);
        screen.DownPayment.Should().Be(5_000_000m);
    }

    [Fact]
    public void CommitDownPayment_KeepsValue_WhenUserLeavesFieldWithNoPrice()
    {
        var screen = With(price: null);

        var change = screen.CommitDownPayment(Left(6_000_000));

        change.Action.Should().Be(NoticeAction.Clear);
        screen.DownPayment.Should().Be(6_000_000m);
    }

    [Fact]
    public void CommitDownPayment_BecomesChosenDownPayment_WhenPriceLaterCutsAndRestoresIt()
    {
        var screen = Starting();
        screen.CommitDownPayment(Slid(2_000_000));
        screen.CommitPrice(Slid(1_500_000));

        screen.CommitPrice(Slid(5_000_000));

        screen.DownPayment.Should().Be(2_000_000m);
    }

    [Fact]
    public void CommitPrice_Throws_WhenNoCommit() =>
        FluentActions.Invoking(() => Starting().CommitPrice(null!)).Should().Throw<ArgumentNullException>();

    [Fact]
    public void CommitDownPayment_Throws_WhenNoCommit() =>
        FluentActions.Invoking(() => Starting().CommitDownPayment(null!)).Should().Throw<ArgumentNullException>();

    [Fact]
    public void CommitTerm_Throws_WhenNoCommit() =>
        FluentActions.Invoking(() => Starting().CommitTerm(null!)).Should().Throw<ArgumentNullException>();

    [Fact]
    public void CommitCarAge_Throws_WhenNoCommit() =>
        FluentActions.Invoking(() => Starting().CommitCarAge(null!)).Should().Throw<ArgumentNullException>();

    private static void StatesItsFigures(ScreenMessage message)
    {
        foreach (var figure in new[] { message.Limit, message.Basis, message.Threshold, message.TermWithinThreshold, message.LimitWithinThreshold }.OfType<string>())
            message.Text.Should().Contain(figure);
    }

    private static MessageKind AwaitingPrompt(CalculatorScreen screen)
    {
        screen.Results.State.Should().Be(PaymentState.AwaitingInput);
        screen.Results.RuleMessages.Should().BeEmpty();
        return screen.Results.Prompt!.Kind;
    }
}
