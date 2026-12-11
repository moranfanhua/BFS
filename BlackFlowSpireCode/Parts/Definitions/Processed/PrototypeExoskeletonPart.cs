namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class PrototypeExoskeletonPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.PrototypeExoskeleton;
    public override string IconId => "rogue_6_scrap_M_06";
    public override int? PurchaseOriginium => 4;
    public override int Uses => 2;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Straight;
    public override int Distance => 3;
}
