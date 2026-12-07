// 地形图

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible007Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 7;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 1;

    public override decimal GetAllyDefenseBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 4, 5, 6, 8) / 100m;
}
