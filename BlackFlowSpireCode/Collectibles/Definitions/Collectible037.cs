// 襁褓金乌

using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible037Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 37;
    public override bool IsSpecialSource => true;

    public override int GetFloorEntryRelics(BlackFlowSpireMap map, BlackFlowSpireCollectibleInventory collectibles) =>
        map.ActIndex == 2 && !collectibles.ThirdFloorEntered ? 3 : 0;
}
