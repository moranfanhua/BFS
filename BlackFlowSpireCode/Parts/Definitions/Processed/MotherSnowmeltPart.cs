namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class MotherSnowmeltPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.MotherSnowmelt;
    public override string IconId => "rogue_6_scrap_M_09";
    public override int? PurchaseOriginium => 8;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Anywhere;
    public override BlackFlowSpirePartDestination Destination => BlackFlowSpirePartDestination.NonCombat;
    public override int HopeGain => 2;
}
