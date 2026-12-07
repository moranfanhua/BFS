// 源私钥

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible210Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 210;
    public override bool IsSpecialSource => true;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Originium: 99);
}
