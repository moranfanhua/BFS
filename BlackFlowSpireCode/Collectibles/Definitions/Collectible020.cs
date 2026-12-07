// 古怪的长笛

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible020Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 20;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 1;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Hope: 4);
}
