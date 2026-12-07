// 襁褓巨龙

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible034Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 34;
    public override bool IsSpecialSource => true;

    public override decimal GetEnemyLifeMultiplier(int floor) => floor < 2 ? 0.5m : 1m;
}
