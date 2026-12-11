// 演出用香水

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible080Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 80;

    public override decimal GetAllyTurnHealingFraction() => 0.02m;
}
