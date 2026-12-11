namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class FrostCrystalTreePart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.FrostCrystalTree;
    public override string IconId => "rogue_6_scrap_G_06";
    public override int? PurchaseOriginium => 12;
    public override int BaseAppraisal => 6;

    public override void OnCombatFinished(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self, int targetLifeLost)
    {
        if (targetLifeLost == 0) self.Adjust(4);
        else inventory.DiscardNatural(self.Id);
    }
}
