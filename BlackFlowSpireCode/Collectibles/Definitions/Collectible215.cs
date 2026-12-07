// 鸭力板

using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible215Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 215;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Originium: 6);

    public override bool RevealMap(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory, bool countInformation) =>
        BlackFlowSpireFog.RevealTraders(map, countInformation ? inventory : null).Count > 0;
}
