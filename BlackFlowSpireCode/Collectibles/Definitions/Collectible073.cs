// 残破合影

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible073Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 73;

    public override decimal GetEnemyDefenseReduction() => 0.1m;

    public override decimal GetEnemyLifeReduction() => 0.05m;
}
