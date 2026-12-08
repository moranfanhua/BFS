namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class SimpleRemotePart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.SimpleRemote;
    public override string IconId => "rogue_6_scrap_M_12";
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.AdjacentEight;
    public override int ActionPointCost => 0;
    public override int ActionPointGain => 3;
}
