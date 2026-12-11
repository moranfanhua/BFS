// 追忆

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible224Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 224;

    public override bool CanReenterFloor(BlackFlowSpireCollectibleInventory collectibles) => !collectibles.ReminiscenceUsed;
}
