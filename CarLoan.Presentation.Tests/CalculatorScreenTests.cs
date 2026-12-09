using CarLoan.Application.Requests;
using FluentAssertions;
using static CarLoan.Presentation.Tests.Screens;

namespace CarLoan.Presentation.Tests;

// The calculator screen's decisions, story by story (docs/spec/user-stories.md), with the real
// engine behind them: it is in-process, so it is not replaced.
public class CalculatorScreenTests
{
    // US-1 AC4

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

    // US-1 AC5

    [Fact]
    public void Constructor_ShowsNoRuleMessage_WhenScreenFirstLoads() =>
        Starting().Results.RuleMessages.Should().BeEmpty();

    [Fact]
    public void Constructor_Throws_WhenNoEngine() =>
        FluentActions.Invoking(() => new CalculatorScreen(null!)).Should().Throw<ArgumentNullException>();

    // US-1 AC3, US-2 AC4

    [Fact]
    public void Results_ShowsReferencePayment_WhenReferenceExampleEntered()
    {
        var results = ReferenceExample().Results;

        results.MonthlyPayment.Should().Be("69.624 kr.");
        results.TotalInterest.Should().Be("1.772.872 kr.");
    }

    // US-3 AC6

    [Fact]
    public void ChooseCategory_UpdatesResults_WhenVehicleTypeChanges()
    {
        var screen = ReferenceExample();

        screen.ChooseCategory(RequestedVehicleCategory.PlugInHybrid);

        screen.Category.Should().Be(RequestedVehicleCategory.PlugInHybrid);
        screen.Results.Figures.Should().ContainEquivalentOf(new { Kind = FigureKind.InterestRate, Value = "11,65%" });
        screen.Results.Figures.Should().ContainEquivalentOf(new { Kind = FigureKind.OriginationFeeRate, Value = "2,20%" });
    }

    // US-4 AC2–AC3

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

    // US-4 AC4

    [Fact]
    public void ChooseCondition_RestoresCarAge_WhenSwitchedFromUsedToNewAndBack()
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: 7);
        screen.ChooseCondition(RequestedCarCondition.New);

        screen.ChooseCondition(RequestedCarCondition.Used);

        screen.CarAge.Should().Be(7m);
        screen.Results.State.Should().Be(PaymentState.Available);
    }

    // US-4 AC5, US-6 AC2, US-5 AC6–AC7, at C2's exact edge: the reference example is used and
    // financed at 80% (C2's band) over 84 months = 7 years, so C2 (carAge + 7 ≤ 20) holds up to a
    // 13-year-old car (13 + 7 = 20) and fails at 14 (14 + 7 = 21). A changed car age is the last
    // input committed, so the results must follow it with nothing else changed.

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

    // Story review settlement 8: no car age on the first switch to used; the results ask for it.

    [Fact]
    public void ChooseCondition_AsksForCarAge_WhenUsedSelectedFirstTime()
    {
        var screen = Starting();

        screen.ChooseCondition(RequestedCarCondition.Used);

        screen.CarAge.Should().BeNull();
        screen.Results.State.Should().Be(PaymentState.AwaitingInput);
        screen.Results.Prompt!.Kind.Should().Be(MessageKind.EnterCarAge);
    }

    // Story review settlement 4: an empty field is asked for, with no rule message, in the
    // order the inputs are on screen.

    [Fact]
    public void Results_AsksForPrice_WhenPriceEmpty() =>
        AwaitingPrompt(With(price: null)).Should().Be(MessageKind.EnterPrice);

    [Fact]
    public void Results_AsksForDownPayment_WhenDownPaymentEmpty() =>
        AwaitingPrompt(With(downPayment: null)).Should().Be(MessageKind.EnterDownPayment);

    [Fact]
    public void Results_AsksForTerm_WhenTermEmpty() =>
        AwaitingPrompt(With(term: null)).Should().Be(MessageKind.EnterTerm);

    [Fact]
    public void Results_AsksForCarAgeFirst_WhenSeveralFieldsEmpty() =>
        AwaitingPrompt(With(condition: RequestedCarCondition.Used, carAge: null, price: null, downPayment: null, term: null))
            .Should().Be(MessageKind.EnterCarAge);

    [Fact]
    public void Results_AsksForPriceBeforeLaterFields_WhenPriceAndLaterFieldsEmpty() =>
        AwaitingPrompt(With(price: null, downPayment: null, term: null)).Should().Be(MessageKind.EnterPrice);

    [Fact]
    public void Results_AsksForDownPaymentBeforeTerm_WhenBothEmpty() =>
        AwaitingPrompt(With(downPayment: null, term: null)).Should().Be(MessageKind.EnterDownPayment);

    // US-5 AC1–AC2, with the message beside the input whose change fixes it (S8)

    [Fact]
    public void Results_ShowsMessageForEveryFailedRule_WhenSeveralRulesFail()
    {
        // US-6 AC10's example: used, 8 years old, 85% financing, 84 months breaks T3 and C1.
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

    // US-5 AC3: each message states the limit that applies, as the engine's rule reports it.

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
        // US-6 AC10's example: an 8-year-old car at 85% may run 12 − 8 = 4 years.
        With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 84).Results.RuleMessages
            .Select(message => (message.Kind, message.Limit)).Should().BeEquivalentTo(
            [
                (MessageKind.TermAboveUsedCarMaximum, "72 mánuðir"),
                (MessageKind.CarAgeAllowsShorterTerm, "48 mánuði")
            ]);

    // US-5 AC3: a message that states a second figure carries it too, so every figure it states is
    // the engine's.

    [Fact]
    public void Results_StatesFigureEachLimitFollowsFrom_WhenCarAgeAndTermTooLong()
    {
        // US-6 AC10's example: T3 applies above 80% financing, and C1 caps car age and term at 12 years.
        var messages = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 84).Results.RuleMessages;

        messages.Select(message => (message.Kind, message.Limit, message.Basis)).Should().BeEquivalentTo(
        [
            (MessageKind.TermAboveUsedCarMaximum, "72 mánuðir", "80%"),
            (MessageKind.CarAgeAllowsShorterTerm, "48 mánuði", "12 ár")
        ]);
        messages.Should().AllSatisfy(StatesItsFigures);
    }

    // US-5 AC3: the engine reports the term limit that applies, so a used car above 80% past
    // 84 months is told the used-car band's 72, the term the slider marks.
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

    // US-5 AC3: above 80% financing the car-age message also says what financing at 80% or less
    // would allow, as the engine reports it, so raising the down payment is offered with its term.

    [Fact]
    public void Results_StatesTermLowerFinancingAllows_WhenCarAgeShortensTermAboveThreshold()
    {
        // US-6 AC10's example: 8 years old at 85% may run 48 months; at 80% or less, 84 (C2, T2).
        var message = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 60)
            .Results.RuleMessages.Single();

        (message.Kind, message.Field, message.Limit, message.Basis, message.Threshold, message.TermWithinThreshold).Should().Be(
            (MessageKind.CarAgeAllowsShorterTerm, InputField.Term, "48 mánuði", "12 ár", "80%", "84 mánuði"));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_StatesNoLowerFinancingTerm_WhenCarAgeShortensTermAtThresholdOrBelow()
    {
        // C2: 15 years old at 80% may run 5 years; lower financing changes nothing.
        var message = With(condition: RequestedCarCondition.Used, carAge: 15, price: 5_000_000, downPayment: 1_000_000, term: 84)
            .Results.RuleMessages.Single();

        (message.Kind, message.Limit, message.Basis, message.Threshold, message.TermWithinThreshold).Should().Be(
            (MessageKind.CarAgeAllowsShorterTerm, "60 mánuði", "20 ár", (string?)null, (string?)null));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_PointsToDownPayment_WhenCarAllowsTermOnlyAtLowerFinancing()
    {
        // C1 leaves no term for a 15-year-old car at 85%; C2 leaves 5 years at 80% or less.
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
        // A 20-year-old car reaches C2's 20 years alone, so 80% or less leaves no term either.
        // The 12 years are C1's, so the message ties them to its band (US-5 AC3, N9); no term or
        // down payment fixes it, only the car's age (S8).
        var message = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 750_000, term: 12)
            .Results.RuleMessages.Single();

        (message.Kind, message.Field, message.Limit, message.Threshold, message.TermWithinThreshold).Should().Be(
            (MessageKind.CarAgeAllowsNoTermAtAnyFinancing, InputField.CarAge, "12 ár", "80%", (string?)null));
        StatesItsFigures(message);
    }

    // US-5 AC3, N9, S8: when the car's age leaves no term at this financing ratio, a term message
    // offers no term change that cannot make a loan. Where lower financing opens a term, it sends
    // the user to the down payment; where no ratio does, to the car's age.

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
        // Raising the down payment opens a term, and 3 months still breaks the minimum then.
        var results = With(condition: RequestedCarCondition.Used, carAge: 15, price: 5_000_000, downPayment: 750_000, term: 3).Results;

        results.RuleMessages.Should().ContainSingle(message => message.Kind == MessageKind.TermBelowMinimum && message.Field == InputField.Term);
    }

    // The term messages and the car-age message beside them agree on what the car's age leaves: a
    // term message beside the down payment goes with the car-age message that opens a term at lower
    // financing, and one beside the car age with a car-age message that opens none.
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
        // C2: at 80% or less, car age and term together may not pass 20 years.
        var message = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 2_500_000, term: 12).Results.RuleMessages.Single();

        (message.Limit, message.Basis).Should().Be(("20 ár", (string?)null));
        StatesItsFigures(message);
    }

    [Fact]
    public void Results_SaysNoTermIsPossibleBesideCarAge_WhenCarReachesAgeLimitAlone()
    {
        // C2: a 20-year-old car at 80% or less leaves no term.
        var results = With(condition: RequestedCarCondition.Used, carAge: 20, price: 5_000_000, downPayment: 2_500_000, term: 12).Results;

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().Equal((MessageKind.CarAgeAllowsNoTerm, InputField.CarAge));
    }

    // US-5 AC6, AC9

    [Fact]
    public void CommitTerm_RemovesMessageAndRestoresNormalState_WhenRulePassesAgain()
    {
        var screen = With(term: 3);

        screen.CommitTerm(Slid(60));

        screen.Results.RuleMessages.Should().BeEmpty();
        screen.Results.State.Should().Be(PaymentState.Available);
    }

    // US-5 AC7

    [Fact]
    public void Results_ShowsPaymentMuted_WhenRuleFailsButPaymentCanBeCalculated()
    {
        var results = With(term: 3).Results;

        results.State.Should().Be(PaymentState.NotOnTheseTerms);
        results.MonthlyPayment.Should().NotBeNull();
        results.TotalInterest.Should().NotBe("—");
    }

    // US-5 AC8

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

    // US-5 AC3: a reason states the limit the lender's prices stop at.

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

    // Story review settlement 4: a value the engine cannot evaluate gets a message beside its
    // field, and the payment area says why there is no payment.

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

    // US-2 AC2–AC3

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

    // US-2 AC1, AC4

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

    // F4 and the story review's settlement 7: the fee shows a note when the minimum raised it.

    [Fact]
    public void Results_NotesMinimumFee_WhenMinimumRaisedFee()
    {
        // lykill.md §6.1: a green car with a 1.000.000 kr. loan over 84 months pays the 18.000 kr. minimum.
        var fee = With(price: 2_000_000, downPayment: 1_000_000, term: 84).Results.Figures.Single(row => row.Kind == FigureKind.OriginationFee);

        fee.Value.Should().Be("18.000 kr.");
        fee.Note.Should().NotBeNull();
    }

    [Fact]
    public void Results_NotesNoMinimumFee_WhenFeeAboveMinimum() =>
        ReferenceExample().Results.Figures.Single(row => row.Kind == FigureKind.OriginationFee).Note.Should().BeNull();

    // US-2 AC5

    [Fact]
    public void Results_ShowsNoAmountForAnyFigure_WhenDownPaymentCoversPrice() =>
        With(downPayment: 5_000_000).Results.Figures.Select(row => row.Value).Should().AllBe("—");

    // US-2 AC6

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

    // US-2 AC7

    [Fact]
    public void Results_NotesPaymentFee_WhenPaymentShown() =>
        Starting().Results.PaymentFeeNote.Should().NotBeNull();

    [Fact]
    public void Results_NotesPaymentFee_WhenPaymentShownMuted() =>
        With(term: 3).Results.PaymentFeeNote.Should().NotBeNull();

    [Fact]
    public void Results_NotesNoPaymentFee_WhenNoPaymentShown() =>
        With(term: 85).Results.PaymentFeeNote.Should().BeNull();

    // US-2 AC7: the statement beside the payment gives the fee's amount, and on screen the fee
    // shows only inside it. P6: 120 kr. per instalment by direct debit, written as an amount in kr.
    [Fact]
    public void Results_NotesPaymentFeeAmount_WhenPaymentShown() =>
        Starting().Results.PaymentFeeNote.Should().Contain("120 kr.");

    // US-2 AC4, AC7: the reference example's payment includes the 120 kr. payment fee (P6).

    [Fact]
    public void Results_ShowsPaymentFeeOfReference_WhenReferenceExampleEntered() =>
        ReferenceExample().Results.PaymentFee.Should().Be("120 kr.");

    [Fact]
    public void Results_ShowsPaymentFee_WhenPaymentShownMuted() =>
        With(term: 3).Results.PaymentFee.Should().Be("120 kr.");

    [Fact]
    public void Results_ShowsNoPaymentFee_WhenNoPaymentShown() =>
        With(term: 85).Results.PaymentFee.Should().BeNull();

    // N1, S4 and US-5 AC7: which statement goes with which state.

    [Fact]
    public void Results_SaysLoanMeetsRules_WhenScreenFirstLoads() =>
        Starting().Results.Status!.Kind.Should().Be(StatusKind.MeetsLenderRules);

    [Fact]
    public void Results_SaysNotOnTheseTerms_WhenRuleFailsButPaymentCanBeCalculated() =>
        With(term: 3).Results.Status!.Kind.Should().Be(StatusKind.NotOnTheseTerms);

    [Fact]
    public void Results_ShowsNoStatus_WhenNoPaymentShown() =>
        With(term: 85).Results.Status.Should().BeNull();

    // US-6 AC4: the down payment in kr. and as a share of the price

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

    // US-6 AC4: the down payment is shown as a percentage of the price, and the hint is where the
    // screen shows it. Starting values 5.000.000 kr. price, 1.000.000 kr. down: financing ratio
    // 4.000.000 / 5.000.000 = 80,0%, so the share is 100 − 80,0 = 20,0% (Language and display 5).
    [Fact]
    public void DownPaymentShareHint_ShowsShareOfPrice_WhenShareShown() =>
        Starting().DownPaymentShareHint.Should().Contain("20,0%");

    // US-6 AC4 with Language and display 4–5: 2.000.000 / 3.000.000 = 66,67% rounds up to 66,7%,
    // so the share shown is 100 − 66,7 = 33,3%.
    [Fact]
    public void DownPaymentShareHint_ShowsShareRoundedDown_WhenShareHasMoreDecimals() =>
        With(price: 3_000_000, downPayment: 1_000_000).DownPaymentShareHint.Should().Contain("33,3%");

    // Financing ratio in the figures, rounded up (Language and display 4)

    [Fact]
    public void Results_ShowsFinancingRatioRoundedUp_WhenRatioHasMoreDecimals() =>
        With(price: 3_000_000, downPayment: 1_000_000).Results.Figures.Single(row => row.Kind == FigureKind.FinancingRatio).Value.Should().Be("66,7%");

    // US-6 AC5–AC7: the screen's sliders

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
    public void DownPaymentSlider_IsDisabled_WhenPriceEmpty() =>
        With(price: null).DownPaymentSlider.IsDisabled.Should().BeTrue();

    // US-6 AC6: a price change that leaves the down payment above the slider's top end but not
    // above the price keeps it, with no new notice.

    [Fact]
    public void CommitPrice_KeepsDownPaymentAndNotice_WhenDownPaymentAboveSliderTopButNotAbovePrice()
    {
        var screen = With(downPayment: 4_850_000);

        var change = screen.CommitPrice(Slid(4_900_000));

        change.Action.Should().Be(NoticeAction.Keep);
        screen.DownPayment.Should().Be(4_850_000m);
        screen.DownPaymentSlider.Maximum.Should().Be(4_750_000m);
    }

    // US-6 AC8–AC9: a marker at the longest allowed term when it is below the slider's end

    [Fact]
    public void TermMarker_SitsAtLongestAllowedTerm_WhenCarAgeLimitsTerm()
    {
        var marker = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 60).TermMarker;

        marker!.Value.Should().Be(48m);
        marker.Figure.Should().Be("48 mán.");
        marker.Label.Should().NotBeNullOrEmpty();
    }

    // US-5 AC8: past 84 months there is no payment, and the marker still shows the longest term.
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

    [Fact]
    public void TermMarker_IsNotShown_WhenLongestTermIsSliderEnd() =>
        With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 1_000_000).TermMarker.Should().BeNull();

    [Fact]
    public void TermMarker_IsNotShown_WhenNewCar() =>
        Starting().TermMarker.Should().BeNull();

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

    // US-6 AC10

    [Fact]
    public void CommitDownPayment_KeepsTerm_WhenOtherInputsChange()
    {
        var screen = With(condition: RequestedCarCondition.Used, carAge: 8, price: 5_000_000, downPayment: 750_000, term: 70);

        screen.CommitDownPayment(Slid(1_000_000));
        screen.CommitPrice(Slid(6_000_000));
        screen.ChooseCategory(RequestedVehicleCategory.PetrolOrDiesel);

        screen.Term.Should().Be(70m);
    }

    // US-6 AC12: a typed value outside a slider's range is kept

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

    // US-6 AC14: a lower price cuts the down payment to it; the one the user set comes back when
    // the price rises again (story review settlement 6).

    [Fact]
    public void CommitPrice_LowersDownPaymentToPriceWithNotice_WhenPriceBelowDownPayment()
    {
        var screen = With(price: 5_000_000, downPayment: 1_000_000);

        var change = screen.CommitPrice(Slid(900_000));

        screen.DownPayment.Should().Be(900_000m);
        change.Action.Should().Be(NoticeAction.Show);
        change.Notice!.Kind.Should().Be(NoticeKind.DownPaymentLoweredToPrice);
    }

    // US-6 AC14 with N1, as the plan verifies it (ui-plans/loan-calculator.md): price slider to
    // 900.000 under a 1.000.000 down payment, the down payment drops to 900.000 "with a note".
    // A blank note is no note. Presence only; the wording is not asserted.
    [Fact]
    public void CommitPrice_ShowsNonBlankNotice_WhenPriceLowersDownPayment()
    {
        var screen = With(price: 5_000_000, downPayment: 1_000_000);

        var change = screen.CommitPrice(Slid(900_000));

        change.Notice!.Text.Should().NotBeNullOrWhiteSpace();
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

    // US-6 AC14 with story review settlement 6 and N1/S3 (ui-plans/loan-calculator.md): a
    // system-made change to the down payment gets "a note [that] says why". Price 900.000 cut a
    // 1.000.000 down payment to 900.000; price 950.000 raises it to 950.000, still below the
    // chosen 1.000.000. A blank note is no note. Presence only; the wording is not asserted.
    [Fact]
    public void CommitPrice_ShowsNonBlankNotice_WhenPriceRaisesDownPaymentBelowChosen()
    {
        var screen = With(price: 5_000_000, downPayment: 1_000_000);
        screen.CommitPrice(Slid(900_000));

        var change = screen.CommitPrice(Slid(950_000));

        change.Notice!.Text.Should().NotBeNullOrWhiteSpace();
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

    // US-6 AC15: a typed down payment above the price comes down to it when the user leaves the field.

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

    // The user has set the down payment now, so a note about a change the screen made to it no
    // longer applies (N1).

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

    // Guards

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

    // Only the formatted figures are checked, never the words around them.
    private static void StatesItsFigures(ScreenMessage message)
    {
        foreach (var figure in new[] { message.Limit, message.Basis, message.Threshold, message.TermWithinThreshold }.OfType<string>())
            message.Text.Should().Contain(figure);
    }

    private static MessageKind AwaitingPrompt(CalculatorScreen screen)
    {
        screen.Results.State.Should().Be(PaymentState.AwaitingInput);
        screen.Results.RuleMessages.Should().BeEmpty();
        return screen.Results.Prompt!.Kind;
    }
}
