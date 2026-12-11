namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class FogTumbleweedPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.FogTumbleweed;
    public override string IconId => "rogue_6_scrap_G_03";
    public override int? PurchaseOriginium => 4;
    public override int BaseAppraisal => 2;

    public override void OnNodesRevealed(BlackFlowSpireNaturalPart self, int count) => self.Adjust(count);
}
