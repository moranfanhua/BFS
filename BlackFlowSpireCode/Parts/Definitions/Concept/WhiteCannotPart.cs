namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class WhiteCannotPart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.WhiteCannot;
    public override string IconId => "rogue_6_scrap_P_08";
    public override int? PurchaseOriginium => 4;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.ValuableNaturalSale;
    public override int? Activations => 1;
    public override int RareRelics => 2;
}
