// 《旧高卢地名源流考》

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible024Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 24;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Shield: 6);
}
