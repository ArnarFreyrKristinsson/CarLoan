namespace CarLoan.Domain.Validators;

/// <summary>
/// A rule that sets the smallest down payment a lender accepts.
/// </summary>
public interface IDownPaymentMinimum
{
    /// <summary>The smallest down payment the rule accepts, in kr.</summary>
    decimal MinimumDownPayment { get; }
}
