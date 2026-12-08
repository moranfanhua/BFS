namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class EchoCornPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.EchoCorn;
    public override string IconId => "rogue_6_scrap_G_04";
    public override int? PurchaseOriginium => 8;
    public override int BaseAppraisal => 4;

    public override void OnCardObtained(BlackFlowSpireNaturalPart self) => self.Adjust(3);
}
