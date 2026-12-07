// 古旧乐谱残章

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible011Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 11;
    public override bool SupportsGradedUpgrades => true;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Hope: 4);

    public override int GetAllySpeedBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 0, 4, 5, 6);
}
