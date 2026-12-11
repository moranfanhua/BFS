namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class PaintedCannotPart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.PaintedCannot;
    public override string IconId => "rogue_6_scrap_P_09";
    public override int? PurchaseOriginium => 8;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.Rest;
    public override int ProcessedParts => 1;
}
