// 血孩子

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible206Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 206;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random)
    {
        while (inventory.TotalPartCount < inventory.Capacity)
            inventory.AddNatural(BlackFlowSpireNaturalPartKind.DriedMossBall);
        return default;
    }
}
