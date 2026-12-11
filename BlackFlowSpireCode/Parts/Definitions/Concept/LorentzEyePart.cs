namespace BlackFlowSpire.Parts.Definitions.Concept;

internal sealed class LorentzEyePart : BlackFlowSpireConceptPartBehavior
{
    public override BlackFlowSpireConceptPartKind Kind => BlackFlowSpireConceptPartKind.LorentzEye;
    public override string IconId => "rogue_6_scrap_P_07";
    public override int? PurchaseOriginium => 4;
    public override BlackFlowSpireConceptTrigger Trigger => BlackFlowSpireConceptTrigger.Vantage;
    public override int? Activations => 1;
    public override bool RevealAll => true;
}
