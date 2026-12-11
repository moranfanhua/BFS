// 急救药箱

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible078Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 78;

    public override decimal GetAllyLifeBonus(BlackFlowSpireCollectible owned, bool hasShield) => 0.35m;
}
