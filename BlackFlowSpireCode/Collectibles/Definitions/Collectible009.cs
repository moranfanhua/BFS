// 林间夜话

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible009Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 9;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 2;

    public override decimal GetAllyDefenseBonus(BlackFlowSpireCollectible owned) => GradeAmount(owned, 6, 7, 8, 10) / 100m;
}
