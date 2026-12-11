namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class SeedPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.Seed;
    public override string IconId => "rogue_6_scrap_G_01";
    public override int? PurchaseOriginium => 4;
    public override int BaseAppraisal => 2;
}
