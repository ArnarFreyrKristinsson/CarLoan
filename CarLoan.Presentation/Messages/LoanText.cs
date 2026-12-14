using static CarLoan.Presentation.Wording.IcelandicFormat;

namespace CarLoan.Presentation.Messages;

// Worded from the rule's code and parameters, never from the engine's own diagnostics, so one
// message per code works for every lender. Each says what is wrong, the limit, and what to change.
internal static class LoanText
{
    public static string Rule(ScreenMessage figures, string lenderName)
    {
        return figures.Kind switch
        {
            MessageKind.LoanAmountBelowMinimum =>
                $"Lánsfjárhæðin þarf að vera að minnsta kosti {figures.Limit} Lækkaðu útborgunina eða hækkaðu kaupverðið.",
            MessageKind.LoanAmountAboveMaximum =>
                $"Lánsfjárhæðin má ekki vera hærri en {figures.Limit} Hækkaðu útborgunina eða lækkaðu kaupverðið.",
            MessageKind.DownPaymentBelowMinimum =>
                $"Útborgunin þarf að vera að minnsta kosti {figures.Limit} Hækkaðu útborgunina.",
            MessageKind.TermBelowMinimum =>
                $"Lánstíminn þarf að vera að minnsta kosti {figures.Limit}. Lengdu lánstímann.",
            MessageKind.TermBelowMinimumWithNoTermForCar =>
                $"Lánstíminn þarf að vera að minnsta kosti {figures.Limit}, en {NoTermForCar}",
            MessageKind.FinancingRatioAboveMaximum =>
                $"Fjármögnunarhlutfallið má ekki vera hærra en {figures.Limit}. Hækkaðu útborgunina eða lækkaðu kaupverðið.",
            MessageKind.TermAboveUsedCarMaximum =>
                $"Á notuðum bíl með fjármögnunarhlutfall yfir {figures.Basis} er lengsti lánstími {figures.Limit}. Styttu lánstímann eða hækkaðu útborgunina.",
            MessageKind.TermAboveUsedCarMaximumWithNoTermLeft =>
                $"Á notuðum bíl með fjármögnunarhlutfall yfir {figures.Basis} er lengsti lánstími {figures.Limit}, en {NoTermAtThisFinancing}",
            MessageKind.TermAboveUsedCarMaximumWithNoTermForCar =>
                $"Á notuðum bíl með fjármögnunarhlutfall yfir {figures.Basis} er lengsti lánstími {figures.Limit}, en {NoTermForCar}",
            MessageKind.TermAboveMaximum =>
                $"Lengsti lánstími er {figures.Limit}. Styttu lánstímann.",
            MessageKind.TermAboveMaximumWithNoTermForCar =>
                $"Lengsti lánstími er {figures.Limit}, en {NoTermForCar}",
            MessageKind.CarAgeAllowsNoTerm =>
                $"{CarAgeLimit(figures.Limit)} Bíllinn nær því hámarki einn og sér, svo enginn lánstími er í boði fyrir þennan bíl, sama hvert fjármögnunarhlutfallið er. {OnlyYoungerCar}",
            MessageKind.CarAgeAllowsNoTermAtAnyFinancing =>
                $"{CarAgeLimitAbove(figures.Threshold, figures.Limit)} Ef fjármögnunarhlutfallið er {figures.Threshold} eða lægra er hámarkið {figures.LimitWithinThreshold}. Bíllinn nær báðum hámörkunum einn og sér, svo enginn lánstími er í boði fyrir þennan bíl. {OnlyYoungerCar}",
            MessageKind.CarAgeAllowsTermAtLowerFinancing =>
                $"{CarAgeLimitAbove(figures.Threshold, figures.Limit)} Bíllinn nær því hámarki einn og sér. Hækkaðu útborgunina: {TermAtThreshold(figures.Threshold, figures.TermWithinThreshold)}",
            MessageKind.CarAgeAllowsShorterTerm when figures.Threshold is not null =>
                $"{CarAgeLimitAbove(figures.Threshold, figures.Basis)} Styttu lánstímann í {figures.Limit} eða skemur, eða hækkaðu útborgunina: {TermAtThreshold(figures.Threshold, figures.TermWithinThreshold)}",
            MessageKind.CarAgeAllowsShorterTerm =>
                $"{CarAgeLimit(figures.Basis)} Styttu lánstímann í {figures.Limit} eða skemur.",
            MessageKind.CarAgeAboveMaximum =>
                $"{CarAgeLimit(figures.Limit)} Styttu lánstímann.",
            _ => $"{lenderName} lánar ekki á þessum kjörum."
        };
    }

    public static string PricingGap(MessageKind kind, string? limit, string lenderName) => kind switch
    {
        MessageKind.NoInterestRate => $"{lenderName} býður enga vexti fyrir fjármögnunarhlutfall yfir {limit}.",
        MessageKind.NoOriginationFee => $"{lenderName} veitir lán til að hámarki {limit}.",
        _ => $"{lenderName} verðleggur ekki lán á þessum kjörum."
    };

    public static string Fixed(MessageKind kind, string? limit = null) => kind switch
    {
        MessageKind.PriceNotPositive => $"Kaupverðið þarf að vera hærra en {limit}",
        MessageKind.PriceTooLarge => "Kaupverðið er of hátt. Lækkaðu kaupverðið.",
        MessageKind.NoLoan => "Útborgunin nær yfir allt kaupverðið, svo það er ekkert lán.",
        MessageKind.TermNotPositive => $"Lánstíminn þarf að vera lengri en {limit}.",
        MessageKind.TermTooLarge => "Lánstíminn er of langur. Styttu lánstímann.",
        MessageKind.EnterCarAge => "Sláðu inn aldur bílsins.",
        MessageKind.EnterPrice => "Sláðu inn kaupverð.",
        MessageKind.EnterDownPayment => "Sláðu inn útborgun.",
        MessageKind.EnterTerm => "Sláðu inn lánstíma.",
        _ => "Athugaðu þetta gildi."
    };

    public static string PaymentFeeNote(string paymentFee) =>
        $"Með greiðslugjaldi, {paymentFee} á hverjum gjalddaga (beingreiðsla).";

    // The contract carries the lender's name in the nominative only, and this line needs the
    // genitive, so the name is written out (owner decision, 2026-12-06).
    public const string MeetsLenderRules = "Stenst lánareglur Lykils";

    public static string DownPaymentShareHint(string share) => $"{share} af kaupverði";

    public static string TermMarker(string longestTerm) => $"Hámark {longestTerm}";

    // The change that helps when the car's age leaves no term at any ratio (US-5 AC3).
    private const string OnlyYoungerCar = "Lán fæst aðeins á yngri bíl.";

    private const string NoTermForCar = $"miðað við aldur bílsins er enginn lánstími í boði fyrir þennan bíl. {OnlyYoungerCar}";

    private const string NoTermAtThisFinancing =
        "miðað við aldur bílsins er enginn lánstími í boði við þetta fjármögnunarhlutfall. Hækkaðu útborgunina.";

    private static string CarAgeLimit(string? maximumCombinedYears) =>
        $"Miðað við núverandi forsendur mega aldur bílsins og lánstíminn samanlagt ekki vera meira en {maximumCombinedYears}.";

    private static string CarAgeLimitAbove(string? threshold, string? maximumCombinedYears) =>
        $"Þegar fjármögnunarhlutfallið er yfir {threshold} mega aldur bílsins og lánstíminn samanlagt ekki vera meira en {maximumCombinedYears}.";

    private static string TermAtThreshold(string? threshold, string? termWithinThreshold) =>
        $"ef fjármögnunarhlutfallið er {threshold} eða lægra er hægt að fá allt að {termWithinThreshold}.";
}
