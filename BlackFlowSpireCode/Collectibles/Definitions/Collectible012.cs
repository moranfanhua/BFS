// 解约协议

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible012Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 12;
    public override bool SupportsGradedUpgrades => true;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Hope: 4);

    public override decimal GetAllyAttackBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 0, 3, 5, 7) / 100m;
}
