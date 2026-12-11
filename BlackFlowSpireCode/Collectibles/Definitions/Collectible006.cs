// 皮特水果什锦

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible006Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 6;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 3;

    private static decimal FruitBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 3, 4, 5, 7) / 100m;

    public override decimal GetAllyAttackBonus(BlackFlowSpireCollectible owned) => FruitBonus(owned);

    public override decimal GetAllyDefenseBonus(BlackFlowSpireCollectible owned) => FruitBonus(owned);

    public override decimal GetAllyLifeBonus(BlackFlowSpireCollectible owned, bool hasShield) => FruitBonus(owned);
}
