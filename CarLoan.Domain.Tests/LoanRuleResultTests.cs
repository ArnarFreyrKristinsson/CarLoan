using CarLoan.Domain.Models;

namespace CarLoan.Domain.Tests;

public class LoanRuleResultTests
{
    [Fact]
    public void Create_SetsParamsToNull_WhenIsValidIsTrue()
    {
        var failureParams = new Dictionary<LoanRuleParameter, decimal> { [LoanRuleParameter.Minimum] = 150000m };

        var result = LoanRuleResult.Create(LoanRuleCode.MinimumDownPayment, true, failureParams);

        Assert.True(result.IsValid);
        Assert.Equal(LoanRuleCode.MinimumDownPayment, result.Code);
        Assert.Null(result.Parameters);
    }
}
