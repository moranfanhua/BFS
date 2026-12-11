// 种植者保单

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible120Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 120;

    public override (int Turns, decimal LifeFraction) UnhurtTurnBlock => (3, 0.2m);
}
