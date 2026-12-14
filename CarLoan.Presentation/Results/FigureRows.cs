using CarLoan.Application;
using CarLoan.Domain.Fees;
using CarLoan.Presentation.Wording;
using static CarLoan.Presentation.Wording.IcelandicFormat;

namespace CarLoan.Presentation.Results;

// The table of figures the results show, read off the engine's answer: no figure is worked out here.
internal static class FigureRows
{
    public static List<FigureRow> For(LoanFigures? loan, LenderLoanEvaluationResult? lender, bool feeDiscountOffered)
    {
        OriginationFee? fee = lender?.OriginationFee;

        List<FigureRow> rows =
        [
            new(FigureKind.LoanAmount, Labels.LoanAmount, OrNoFigure(loan?.LoanAmount, Krona)),
            new(FigureKind.FinancingRatio, Labels.FinancingRatio, OrNoFigure(loan is null ? null : ShownShare.FinancingRatio(loan), Ratio)),
            new(FigureKind.InterestRate, Labels.InterestRate, OrNoFigure(lender?.InterestRate, Rate)),
            new(FigureKind.OriginationFeeRate, Labels.OriginationFeeRate, OrNoFigure(fee?.EffectiveRate, Rate)),
            new(FigureKind.OriginationFee, Labels.OriginationFee, OrNoFigure(fee?.Amount, Krona), fee?.MinimumFeeApplied == true ? Labels.MinimumFee : null)
        ];

        if (feeDiscountOffered)
            rows.Add(new(FigureKind.AmountSaved, Labels.AmountSaved, OrNoFigure(fee?.AmountSaved, Krona)));

        rows.Add(new(FigureKind.RegistrationFee, Labels.RegistrationFee, OrNoFigure(lender?.RegistrationFee, Krona)));
        rows.Add(new(FigureKind.Principal, Labels.Principal, OrNoFigure(lender?.Principal, Krona)));

        return rows;
    }
}
