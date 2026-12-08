namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class WhiteBirdPart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.WhiteBird;
    public override string IconId => "rogue_6_scrap_P_01";
    public override int? PurchaseOriginium => 4;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.Combat;
    public override int? Activations => 1;
    public override int AttackSpeed => 50;
    public override int VictoryRelics => 1;
}
