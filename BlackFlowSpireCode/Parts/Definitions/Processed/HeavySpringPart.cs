namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class HeavySpringPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.HeavySpring;
    public override string IconId => "rogue_6_scrap_M_04";
    public override int? PurchaseOriginium => 6;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.DiamondTwo;
    public override int ActionPointCost => 0;
    public override bool ExpiresOnFloorChange => true;
}
