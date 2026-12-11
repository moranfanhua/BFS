// 异铁小圆盾

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible047Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 47;

    public override decimal GetAllyDefenseBonus(BlackFlowSpireCollectible owned) => 0.15m;
}
