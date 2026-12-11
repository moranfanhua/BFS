// 染血辞典

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible124Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 124;

    public override (int ThresholdPercent, decimal LifeFraction) LowLifeTurnBlock => (10, 1m);
}
