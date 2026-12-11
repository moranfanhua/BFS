// 教堂救济餐券

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible010Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 10;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 2;

    public override decimal GetAllyLifeBonus(BlackFlowSpireCollectible owned, bool hasShield) => GradeAmount(owned, 6, 7, 8, 10) / 100m;
}
