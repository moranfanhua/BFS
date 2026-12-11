// 战术背心

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible121Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 121;

    public override decimal GetBlockedAllyAttackBonus() => 0.4m;
}
