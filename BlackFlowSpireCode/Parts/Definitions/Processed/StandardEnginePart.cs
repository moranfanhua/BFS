namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class StandardEnginePart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.StandardEngine;
    public override string IconId => "rogue_6_scrap_M_03";
    public override int? PurchaseOriginium => 4;
    public override int Uses => 3;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.AdjacentEight;
}
