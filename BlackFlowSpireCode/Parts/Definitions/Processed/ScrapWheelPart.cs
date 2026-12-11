namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class ScrapWheelPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.ScrapWheel;
    public override string IconId => "rogue_6_scrap_M_01";
    public override int? PurchaseOriginium => 2;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Straight;
    public override int Distance => 2;
}
