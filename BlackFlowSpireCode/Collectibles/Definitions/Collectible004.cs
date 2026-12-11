// 尖叫樱桃

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible004Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 4;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 2;

    public override decimal GetAllyAttackBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 2, 4, 6, 8) / 100m;
}
