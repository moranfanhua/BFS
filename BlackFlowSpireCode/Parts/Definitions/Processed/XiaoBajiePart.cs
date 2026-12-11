namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class XiaoBajiePart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.XiaoBajie;
    public override string IconId => "rogue_6_scrap_M_07";
    public override int? PurchaseOriginium => 4;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Anywhere;
    public override BlackFlowSpirePartDestination Destination => BlackFlowSpirePartDestination.NonCombat;
    public override int ActionPointCost => 0;
    public override bool ExpiresOnFloorChange => true;
    public override bool RandomDestination => true;
}
