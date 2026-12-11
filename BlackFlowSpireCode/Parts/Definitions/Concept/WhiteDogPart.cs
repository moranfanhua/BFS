namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class WhiteDogPart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.WhiteDog;
    public override string IconId => "rogue_6_scrap_P_02";
    public override int? PurchaseOriginium => 4;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.NonCombat;
    public override int? Activations => 1;
    public override int Relics => 1;
}
