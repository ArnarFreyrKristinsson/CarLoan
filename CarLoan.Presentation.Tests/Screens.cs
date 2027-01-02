using CarLoan.Application.Requests;

namespace CarLoan.Presentation.Tests;

internal static class Screens
{
    public static CalculatorScreen Starting() => new(Engines.Lykill());

    public static CalculatorScreen ReferenceExample() =>
        With(RequestedVehicleCategory.ElectricOrHydrogen, RequestedCarCondition.Used, carAge: 5, price: 5_000_000, downPayment: 1_000_000, term: 84);

    public static CalculatorScreen With(
        RequestedVehicleCategory category = RequestedVehicleCategory.ElectricOrHydrogen,
        RequestedCarCondition condition = RequestedCarCondition.New,
        decimal? carAge = null,
        decimal? price = 5_000_000,
        decimal? downPayment = 1_000_000,
        decimal? term = 60)
    {
        var screen = Starting();
        screen.ChooseCategory(category);
        screen.ChooseCondition(condition);
        screen.CommitCarAge(Slid(carAge));
        screen.CommitPrice(Slid(price));
        screen.CommitDownPayment(Slid(downPayment));
        screen.CommitTerm(Slid(term));
        return screen;
    }

    public static FieldCommit Slid(decimal? value) => new(value, CommitSource.Slider);

    public static FieldCommit Typed(decimal? value) => new(value, CommitSource.TypingPause);

    public static FieldCommit Left(decimal? value) => new(value, CommitSource.LeftField);
}
