namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class LoveGrassPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.LoveGrass;
    public override string IconId => "rogue_6_scrap_G_17";
    public override int? PurchaseOriginium => 8;
    public override int BaseAppraisal => 4;

    public override void OnCombatFinished(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self, int targetLifeLost) =>
        self.Adjust(6);
}
