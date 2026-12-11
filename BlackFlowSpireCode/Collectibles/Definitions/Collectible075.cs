// 迷迭香之拥

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible075Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 75;

    public override decimal GetEnemyDefenseReduction() => 0.3m;

    public override decimal GetEnemyLifeReduction() => 0.15m;
}
