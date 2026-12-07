// 他缚

using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible123Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 123;

    public override int GetEnergyCostDiscount(BlackFlowSpireEngineInventory inventory) => 1;

    public override int GetOtherBondStacks() => 3;
}
