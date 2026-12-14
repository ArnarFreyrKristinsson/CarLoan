using CarLoan.Domain.Models;
using CarLoan.Presentation.Input;
using static CarLoan.Presentation.Wording.IcelandicFormat;

namespace CarLoan.Presentation.Messages;

// Why the lender has no price, shown beside the input whose change brings one back.
internal static class PricingGapMessages
{
    public static ScreenMessage For(PricingGap gap, string lenderName)
    {
        var kind = gap.Code switch
        {
            PricingGapCode.InterestRate => MessageKind.NoInterestRate,
            PricingGapCode.OriginationFee => MessageKind.NoOriginationFee,
            _ => MessageKind.NotPriced
        };

        var field = gap.Code switch
        {
            PricingGapCode.OriginationFee => InputField.Term,
            PricingGapCode.InterestRate => InputField.DownPayment,
            _ => InputField.None
        };

        string? limit = kind switch
        {
            MessageKind.NoInterestRate => Limit(gap.Maximum),
            MessageKind.NoOriginationFee => MonthsAfterTil(gap.Maximum),
            _ => null
        };

        return new(kind, field, LoanText.PricingGap(kind, limit, lenderName), limit);
    }
}
