// 未知仪器

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible079Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 79;

    public override decimal GetAllyLifeBonus(BlackFlowSpireCollectible owned, bool hasShield) => 0.5m;
}
