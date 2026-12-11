namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class EmergencyEjectionSeatPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.EmergencyEjectionSeat;
    public override string IconId => "rogue_6_scrap_M_13";
    public override int? PurchaseOriginium => 4;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Anywhere;
    public override BlackFlowSpirePartDestination Destination => BlackFlowSpirePartDestination.Exit;
}
