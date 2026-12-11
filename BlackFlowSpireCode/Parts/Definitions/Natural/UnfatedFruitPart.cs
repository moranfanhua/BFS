using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class UnfatedFruitPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.UnfatedFruit;
    public override string IconId => "rogue_6_scrap_G_18";
    public override int BaseAppraisal => 4;
    public override bool RefreshesTraderOnSale => true;

    public override void OnNodeEntered(BlackFlowSpireMap map, BlackFlowSpireNode node, bool isCombat, BlackFlowSpireNaturalPart self)
    {
        if (!isCombat && node.Content == BlackFlowSpireNodeContent.Shop) self.Adjust(10);
    }
}
