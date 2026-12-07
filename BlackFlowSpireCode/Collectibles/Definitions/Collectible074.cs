// 恐鱼干

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible074Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 74;

    public override decimal GetEnemyDefenseReduction() => 0.2m;

    public override decimal GetEnemyLifeReduction() => 0.1m;
}
