namespace CarLoan.Domain.Models;

public sealed record LoanRuleResult
{
    private LoanRuleResult(bool isValid, LoanRuleCode code, IReadOnlyDictionary<LoanRuleParameter, decimal>? parameters)
    {
        IsValid = isValid;
        Code = code;
        Parameters = parameters;
    }

    public bool IsValid { get; }

    public LoanRuleCode Code { get; }

    public IReadOnlyDictionary<LoanRuleParameter, decimal>? Parameters { get; }

    /// <summary>
    /// Records the outcome of one lender rule, carrying the limits behind it only when the loan fails, so
    /// the buyer can be told what to change.
    /// </summary>
    public static LoanRuleResult Create(
        LoanRuleCode code,
        bool isValid,
        IReadOnlyDictionary<LoanRuleParameter, decimal>? failureParams = null) =>
        new(isValid, code, isValid ? null : failureParams);
}
