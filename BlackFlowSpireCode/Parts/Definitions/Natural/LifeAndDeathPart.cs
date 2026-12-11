namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class LifeAndDeathPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.LifeAndDeath;
    public override string IconId => "rogue_6_scrap_G_14";
    public override int? PurchaseOriginium => 6;
    public override int BaseAppraisal => 1;
    public override int MovementPaymentOriginium => 1;
    public override int MovementPaymentAppraisalGain => 3;
}
