namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class SeedPodPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.SeedPod;
    public override string IconId => "rogue_6_scrap_G_19";
    public override int? PurchaseOriginium => 6;
    public override int BaseAppraisal => 3;

    public override void OnFloorChanged(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self) =>
        inventory.AddNatural(BlackFlowSpireNaturalPartKind.Seed);
}
