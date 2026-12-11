// 咖啡平原咖啡糖

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible005Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 5;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 2;

    public override int GetAllySpeedBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 2, 4, 6, 8);
}
