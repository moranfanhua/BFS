namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class PaintedAegirPart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.PaintedAegir;
    public override string IconId => "rogue_6_scrap_P_06";
    public override int? PurchaseOriginium => 8;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.Exchange;
    public override int Relics => 2;
}
