namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class HornPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.Horn;
    public override string IconId => "rogue_6_scrap_M_15";
    public override int? PurchaseOriginium => 2;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.DiamondTwo;
    public override BlackFlowSpirePartDestination Destination => BlackFlowSpirePartDestination.Combat;
}
