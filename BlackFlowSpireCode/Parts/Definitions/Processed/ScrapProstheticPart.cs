namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class ScrapProstheticPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.ScrapProsthetic;
    public override string IconId => "rogue_6_scrap_M_02";
    public override int? PurchaseOriginium => 2;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.AdjacentEight;
}
