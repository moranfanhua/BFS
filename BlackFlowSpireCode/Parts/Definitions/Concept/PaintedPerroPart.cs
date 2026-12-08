namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class PaintedPerroPart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.PaintedPerro;
    public override string IconId => "rogue_6_scrap_P_05";
    public override int? PurchaseOriginium => 8;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.Wish;
    public override int Relics => 1;
}
