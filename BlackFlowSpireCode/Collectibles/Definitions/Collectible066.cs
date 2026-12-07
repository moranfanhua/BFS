// 湖中神盾

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible066Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 66;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Shield: 1);

    public override decimal GetAllyLifeBonus(BlackFlowSpireCollectible owned, bool hasShield) => hasShield ? 0.6m : 0m;
}
