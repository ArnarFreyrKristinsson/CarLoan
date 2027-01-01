using CarLoan.Application.Requests;
using CarLoan.Domain.Validators;
using FluentAssertions;

namespace CarLoan.Application.Tests;

public class LenderLimitsTests
{
    private static readonly IMultiLenderLoanApplicationService _lykill = Engines.Lykill();

    [Fact]
    public void GetLenderLimits_ReportsLykillsLimits_WhenLykillIsTheLender()
    {
        _lykill.GetLenderLimits().Should().Be(new LenderLimits(900_000m, 150_000m, 6, 84));
    }
}
