namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class CannotsTentaclePart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.CannotsTentacle;
    public override string IconId => "rogue_6_scrap_M_10";
    public override int? PurchaseOriginium => 12;
    public override int Uses => 2;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Anywhere;
    public override BlackFlowSpirePartDestination Destination => BlackFlowSpirePartDestination.Trader;
    public override int OriginiumGain => 4;
    public override bool RequiresObservedTarget => true;
}
