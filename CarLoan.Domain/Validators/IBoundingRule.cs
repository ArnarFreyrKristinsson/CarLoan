namespace CarLoan.Domain.Validators;

public interface IBoundingRule
{
    LenderBounds Narrow(LenderBounds bounds);
}
