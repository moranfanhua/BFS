// 凉拌海草

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible002Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 2;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 1;

    public override int GetAllySpeedBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 1, 3, 5, 7);
}
