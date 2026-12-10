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

    public static LoanRuleResult Create(
        LoanRuleCode code,
        bool isValid,
        IReadOnlyDictionary<LoanRuleParameter, decimal>? failureParams = null) =>
        new(isValid, code, isValid ? null : failureParams);
}
