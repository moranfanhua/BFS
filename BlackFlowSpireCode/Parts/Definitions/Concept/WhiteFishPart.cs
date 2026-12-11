namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class WhiteFishPart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.WhiteFish;
    public override string IconId => "rogue_6_scrap_P_03";
    public override int? PurchaseOriginium => 4;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.AnyNode;
    public override int? Activations => 1;
    public override int Shield => 3;
}
