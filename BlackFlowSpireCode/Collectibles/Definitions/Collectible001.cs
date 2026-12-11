// 精选兽肉罐头

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible001Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 1;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 1;

    public override int GetAllyTurnHealing(BlackFlowSpireCollectible owned) => GradeAmount(owned, 1, 2, 3, 4);
}
