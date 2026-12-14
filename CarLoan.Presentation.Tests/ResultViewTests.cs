using CarLoan.Application.Requests;
using CarLoan.Application;
using CarLoan.Domain.Models;
using FluentAssertions;

namespace CarLoan.Presentation.Tests;

// The paths of the results that Lykill's own rules cannot reach, from answers built to the
// contract (docs/api-contract.md): a lender whose rule leaves the term unlimited, codes the
// contract may gain later, and input errors the screen's own fields cannot produce.
public class ResultViewTests
{
    // Whether the row for the amount saved shows is the engine's answer, given apart from the outcome.
    private const bool FeeDiscountOffered = true;

    private static readonly LoanFigures _figures = new(4_000_000m, 80m, 20m);

    // US-2 AC2–AC3

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void For_ShowsAmountSavedRowOnlyWhenFeeDiscountOffered_WhenPaymentShown(bool offered) =>
        ResultView.For(Accepted(), offered).Figures.Any(row => row.Kind == FigureKind.AmountSaved).Should().Be(offered);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void For_ShowsAmountSavedRowOnlyWhenFeeDiscountOffered_WhenInputError(bool offered)
    {
        var invalid = new LoanEvaluationOutcome.InvalidRequest([new InputError(nameof(LoanRequest.PurchasePrice), InputErrorKind.MustBePositive)]);

        ResultView.For(invalid, offered).Figures.Any(row => row.Kind == FigureKind.AmountSaved).Should().Be(offered);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AwaitingInput_ShowsAmountSavedRowOnlyWhenFeeDiscountOffered_WhenFieldEmpty(bool offered) =>
        ResultView.AwaitingInput(InputField.Term, offered).Figures.Any(row => row.Kind == FigureKind.AmountSaved).Should().Be(offered);

    [Fact]
    public void For_SaysShortenTermWithoutLimit_WhenCarAgeFailsAndNoRuleLimitsTerm()
    {
        var results = ResultView.For(Declined(CarAgeFailure(), longestTerm: null), FeeDiscountOffered);

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().Equal((MessageKind.CarAgeAboveMaximum, InputField.Term));
    }

    [Fact]
    public void For_StatesCombinedAgeLimitAlone_WhenCarAgeFailsAndNoRuleLimitsTerm() =>
        ResultView.For(Declined(CarAgeFailure(), longestTerm: null), FeeDiscountOffered).RuleMessages
            .Select(message => (message.Limit, message.Basis)).Should().Equal(("12 ár", (string?)null));

    // US-5 AC3: the message states the limit that applies. Only the formatted figure is checked:
    // MaximumCombinedYears 12 is written as "12 ár".
    [Fact]
    public void For_StatesCombinedAgeLimitInMessage_WhenCarAgeFailsAndNoRuleLimitsTerm() =>
        ResultView.For(Declined(CarAgeFailure(), longestTerm: null), FeeDiscountOffered).RuleMessages
            .Single().Text.Should().Contain("12 ár");

    [Fact]
    public void For_SaysRuleNotMetBesideNoInput_WhenRuleCodeUnknown()
    {
        var unknown = LoanRuleResult.Create((LoanRuleCode)99, isValid: false, new Dictionary<LoanRuleParameter, decimal>());

        var results = ResultView.For(Declined(unknown, longestTerm: null), FeeDiscountOffered);

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().Equal((MessageKind.RuleNotMet, InputField.None));
    }

    // A lender whose used-car band is not the tighter one: the general term limit applies at every
    // ratio, so raising the down payment cannot fix it, and shortening stays a step on the way even
    // when the car's age leaves a term only at lower financing (US-5 AC3, S8).
    [Theory]
    [InlineData(false, 72)]
    [InlineData(true, 0)]
    public void For_KeepsGeneralTermMessageBesideTerm_WhetherOrNotLowerFinancingIsNeeded(bool carAgeFails, int longestTerm)
    {
        var term = LoanRuleResult.Create(LoanRuleCode.MaximumLoanPeriod, isValid: false, new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumLoanPeriodMonths] = 84m
        });
        LoanRuleResult[] failures = carAgeFails ? [term, CarAgeFailure(termWithinThreshold: 60m)] : [term];
        var evaluated = new LoanEvaluationOutcome.Evaluated([Lender(failures, null, null, [], longestTerm)], _figures);

        var message = ResultView.For(evaluated, FeeDiscountOffered).RuleMessages.Single(message => message.Kind == MessageKind.TermAboveMaximum);

        message.Field.Should().Be(InputField.Term);
    }

    // A longest term of 0 that the car's age did not set says nothing about the car.
    [Fact]
    public void For_KeepsMinimumTermMessageBesideTerm_WhenNoTermLeftWithoutCarAgeFailure()
    {
        var term = LoanRuleResult.Create(LoanRuleCode.MinimumLoanPeriod, isValid: false, new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.Minimum] = 6m
        });

        var results = ResultView.For(Declined(term, longestTerm: 0), FeeDiscountOffered);

        results.RuleMessages.Select(message => (message.Kind, message.Field)).Should().Equal((MessageKind.TermBelowMinimum, InputField.Term));
    }

    [Fact]
    public void For_SaysRuleNotMetOnce_WhenTwoUnknownRuleCodesFail()
    {
        var first = LoanRuleResult.Create((LoanRuleCode)98, isValid: false, new Dictionary<LoanRuleParameter, decimal>());
        var second = LoanRuleResult.Create((LoanRuleCode)99, isValid: false, new Dictionary<LoanRuleParameter, decimal>());
        var evaluated = new LoanEvaluationOutcome.Evaluated([Lender([first, second], 69_624.43m, 1_772_872m, [], longestTerm: null)], _figures);

        ResultView.For(evaluated, FeeDiscountOffered).RuleMessages.Select(message => message.Kind).Should().Equal(MessageKind.RuleNotMet);
    }

    [Fact]
    public void For_StatesNoLimit_WhenRuleCodeUnknown()
    {
        var unknown = LoanRuleResult.Create((LoanRuleCode)99, isValid: false, new Dictionary<LoanRuleParameter, decimal>());

        ResultView.For(Declined(unknown, longestTerm: null), FeeDiscountOffered).RuleMessages.Single().Limit.Should().BeNull();
    }

    [Fact]
    public void For_SaysLoanNotPricedBesideNoInput_WhenPricingGapCodeUnknown()
    {
        var results = ResultView.For(Unpriced(new PricingGap((PricingGapCode)99, 0m, 1m)), FeeDiscountOffered);

        results.Reasons.Select(reason => (reason.Kind, reason.Field)).Should().Equal((MessageKind.NotPriced, InputField.None));
    }

    [Fact]
    public void For_StatesNoLimit_WhenPricingGapCodeUnknown() =>
        ResultView.For(Unpriced(new PricingGap((PricingGapCode)99, 0m, 1m)), FeeDiscountOffered).Reasons.Single().Limit.Should().BeNull();

    [Fact]
    public void For_SaysCheckValueBesideItsField_WhenInputErrorHasNoMessageOfItsOwn()
    {
        var invalid = new LoanEvaluationOutcome.InvalidRequest([new InputError(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative)]);

        var results = ResultView.For(invalid, FeeDiscountOffered);

        results.InputErrorFor(InputField.CarAge)!.Kind.Should().Be(MessageKind.InvalidValue);
        results.Reasons.Select(reason => (reason.Kind, reason.Field)).Should().Equal((MessageKind.InvalidValue, InputField.None));
    }

    [Fact]
    public void For_GivesOneReason_WhenTwoInputErrorsReadTheSame()
    {
        var invalid = new LoanEvaluationOutcome.InvalidRequest(
        [
            new InputError(nameof(LoanRequest.CarAgeInYears), InputErrorKind.MustNotBeNegative),
            new InputError(nameof(LoanRequest.VehicleCategory), InputErrorKind.Unsupported)
        ]);

        var results = ResultView.For(invalid, FeeDiscountOffered);

        results.Reasons.Select(reason => (reason.Kind, reason.Field)).Should().Equal((MessageKind.InvalidValue, InputField.None));
    }

    [Fact]
    public void For_ShowsInputErrorBesideNoInput_WhenFieldIsNotOnScreen()
    {
        var invalid = new LoanEvaluationOutcome.InvalidRequest([new InputError(nameof(LoanRequest.VehicleCategory), InputErrorKind.Unsupported)]);

        var results = ResultView.For(invalid, FeeDiscountOffered);

        results.InputErrorFor(InputField.None)!.Kind.Should().Be(MessageKind.InvalidValue);
    }

    [Fact]
    public void For_ShowsInputErrorBesideDownPayment_WhenDownPaymentIsNegative()
    {
        var invalid = new LoanEvaluationOutcome.InvalidRequest([new InputError(nameof(LoanRequest.DownPayment), InputErrorKind.MustNotBeNegative)]);

        ResultView.For(invalid, FeeDiscountOffered).InputErrorFor(InputField.DownPayment)!.Kind.Should().Be(MessageKind.InvalidValue);
    }

    [Fact]
    public void MessagesFor_GivesRuleMessagesAndReasonsAboutOneInput_WhenBothConcernIt()
    {
        var results = ResultView.For(Unpriced(new PricingGap(PricingGapCode.OriginationFee, 1m, 84m), CarAgeFailure()), FeeDiscountOffered);

        results.MessagesFor(InputField.Term).Select(message => message.Kind)
            .Should().Equal(MessageKind.CarAgeAboveMaximum, MessageKind.NoOriginationFee);
        results.MessagesFor(InputField.DownPayment).Should().BeEmpty();
    }

    // N1, S4 and US-5 AC7: which statement goes with which state.

    [Fact]
    public void Status_SaysLoanMeetsRules_WhenLenderAccepts() =>
        ResultView.For(Accepted(), FeeDiscountOffered).Status!.Kind.Should().Be(StatusKind.MeetsLenderRules);

    [Fact]
    public void Status_SaysNotOnTheseTerms_WhenLenderDeclinesPricedLoan() =>
        ResultView.For(Declined(CarAgeFailure(), longestTerm: null), FeeDiscountOffered).Status!.Kind.Should().Be(StatusKind.NotOnTheseTerms);

    [Fact]
    public void Status_IsNotShown_WhenNoPayment() =>
        ResultView.For(Unpriced(new PricingGap(PricingGapCode.InterestRate, 0m, 90m)), FeeDiscountOffered).Status.Should().BeNull();

    // US-2 AC7, P6

    [Fact]
    public void PaymentFee_IsLenderFeeInKronur_WhenPaymentShown() =>
        ResultView.For(Accepted(), FeeDiscountOffered).PaymentFee.Should().Be("120 kr.");

    [Fact]
    public void For_ShowsAvailablePayment_WhenOnlyLenderAccepts()
    {
        var results = ResultView.For(Accepted(), FeeDiscountOffered);

        results.State.Should().Be(PaymentState.Available);
        results.MonthlyPayment.Should().Be("69.624 kr.");
    }

    [Fact]
    public void For_Throws_WhenNoOutcome() =>
        FluentActions.Invoking(() => ResultView.For(null!, FeeDiscountOffered)).Should().Throw<ArgumentNullException>();

    [Fact]
    public void AwaitingInput_AsksForField_WhenFieldEmpty()
    {
        var results = ResultView.AwaitingInput(InputField.Term, FeeDiscountOffered);

        results.State.Should().Be(PaymentState.AwaitingInput);
        results.Prompt!.Kind.Should().Be(MessageKind.EnterTerm);
        results.MonthlyPayment.Should().BeNull();
        results.TotalInterest.Should().Be("—");
        results.PaymentFeeNote.Should().BeNull();
        results.PaymentFee.Should().BeNull();
        results.Status.Should().BeNull();
        results.Reasons.Should().BeEmpty();
    }

    [Fact]
    public void AwaitingInput_Throws_WhenFieldIsNoInput() =>
        FluentActions.Invoking(() => ResultView.AwaitingInput(InputField.None, FeeDiscountOffered))
            .Should().Throw<ArgumentOutOfRangeException>();

    private static LoanRuleResult CarAgeFailure() =>
        LoanRuleResult.Create(LoanRuleCode.CarAge, isValid: false, new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumCombinedYears] = 12m,
            [LoanRuleParameter.LoanRatioThreshold] = 80m,
            [LoanRuleParameter.CombinedYears] = 15m
        });

    private static LoanRuleResult CarAgeFailure(decimal termWithinThreshold) =>
        LoanRuleResult.Create(LoanRuleCode.CarAge, isValid: false, new Dictionary<LoanRuleParameter, decimal>
        {
            [LoanRuleParameter.MaximumCombinedYears] = 12m,
            [LoanRuleParameter.LoanRatioThreshold] = 80m,
            [LoanRuleParameter.CombinedYears] = 15m,
            [LoanRuleParameter.MaximumLoanPeriodMonthsWithinThreshold] = termWithinThreshold,
            [LoanRuleParameter.MaximumCombinedYearsWithinThreshold] = 20m
        });

    private static LoanEvaluationOutcome.Evaluated Accepted() =>
        new([Lender([], 69_624.43m, 1_772_872m, [], longestTerm: 84)], _figures);

    private static LoanEvaluationOutcome.Evaluated Declined(LoanRuleResult failure, int? longestTerm) =>
        new([Lender([failure], 69_624.43m, 1_772_872m, [], longestTerm)], _figures);

    private static LoanEvaluationOutcome.Evaluated Unpriced(PricingGap gap, params LoanRuleResult[] failures) =>
        new([Lender(failures, null, null, [gap], longestTerm: null)], _figures);

    private static LenderLoanEvaluationResult Lender(
        IReadOnlyList<LoanRuleResult> rules, decimal? payment, decimal? totalInterest, IReadOnlyList<PricingGap> gaps, int? longestTerm) =>
        new("Any lender", rules, payment, 10.95m, null, 1_500m, 120m, null, totalInterest, gaps, longestTerm);
}
