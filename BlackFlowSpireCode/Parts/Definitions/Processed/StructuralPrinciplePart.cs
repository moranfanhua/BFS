namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class StructuralPrinciplePart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.StructuralPrinciple;
    public override string IconId => "rogue_6_scrap_M_11";
    public override int Uses => 3;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Anywhere;
}
