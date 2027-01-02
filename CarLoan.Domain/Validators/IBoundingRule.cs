namespace CarLoan.Domain.Validators;

public interface IBoundingRule
{
    /// <summary>
    /// Adds a rule's own limit to what the lender allows overall, which sets how far the calculator's
    /// sliders reach.
    /// </summary>
    LenderBounds Narrow(LenderBounds bounds);
}
