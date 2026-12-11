// 神音海螺

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible008Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 8;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 1;

    public override decimal GetAllyLifeBonus(BlackFlowSpireCollectible owned, bool hasShield) => GradeAmount(owned, 4, 5, 6, 8) / 100m;
}
