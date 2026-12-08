namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class PaintedLiberiPart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.PaintedLiberi;
    public override string IconId => "rogue_6_scrap_P_04";
    public override int? PurchaseOriginium => 8;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.Combat;
    public override int AttackSpeed => 35;
}
