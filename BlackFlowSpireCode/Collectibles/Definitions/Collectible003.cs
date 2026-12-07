// 橙味风暴

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible003Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 3;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 1;

    public override decimal GetAllyAttackBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 1, 3, 5, 7) / 100m;
}
