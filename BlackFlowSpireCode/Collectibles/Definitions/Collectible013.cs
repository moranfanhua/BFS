// 女妖之吻

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible013Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 13;
    public override bool SupportsGradedUpgrades => true;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Hope: GradeAmount(item, 8, 9, 10, 12));
}
