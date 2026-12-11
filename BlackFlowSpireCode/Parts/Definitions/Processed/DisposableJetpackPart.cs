namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class DisposableJetpackPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.DisposableJetpack;
    public override string IconId => "rogue_6_scrap_M_08";
    public override int? PurchaseOriginium => 8;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Anywhere;
    public override int ActionPointCost => 0;
}
