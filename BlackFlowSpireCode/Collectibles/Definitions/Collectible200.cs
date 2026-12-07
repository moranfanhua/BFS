// 空床

using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible200Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 200;

    public override int GetEnergyCostDiscount(BlackFlowSpireEngineInventory inventory) =>
        inventory.Capacity - inventory.TotalPartCount >= 4 ? 1 : 0;
}
