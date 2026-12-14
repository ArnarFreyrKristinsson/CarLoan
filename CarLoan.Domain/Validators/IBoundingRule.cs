namespace CarLoan.Domain.Validators;

// A rule whose limit holds for every loan the lender makes, whatever the car, so a screen can bound
// its inputs with it.
public interface IBoundingRule
{
    LenderBounds Narrow(LenderBounds bounds);
}
