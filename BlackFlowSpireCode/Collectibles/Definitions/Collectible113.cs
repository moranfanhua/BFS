// 红日冠冕

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible113Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 113;

    // The existing wish effect applies to copies already in the inventory.
    public override bool CanAcquire(BlackFlowSpireCollectible item) => false;

    public override int GetWishOfferBonus() => 1;
}
