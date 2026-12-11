namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class BloodMushroomPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.BloodMushroom;
    public override string IconId => "rogue_6_scrap_G_02";
    public override int? PurchaseOriginium => 4;
    public override int BaseAppraisal => 2;

    public override void OnCombatFinished(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self, int targetLifeLost) =>
        self.Adjust(2);
}
