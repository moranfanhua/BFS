namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class GrowingMossPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.GrowingMoss;
    public override string IconId => "rogue_6_scrap_G_07";
    public override int? PurchaseOriginium => 12;
    public override int BaseAppraisal => 1;

    public override void OnSelfObtained(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self)
    {
        for (var index = 0; index < 3; index++) inventory.AddNatural(BlackFlowSpireNaturalPartKind.DriedMossBall);
    }

    public override void OnOtherPartObtained(BlackFlowSpireNaturalPart self) => self.Adjust(1);
}
