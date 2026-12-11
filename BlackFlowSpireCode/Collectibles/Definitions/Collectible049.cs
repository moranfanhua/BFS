// 古旧的蒸汽甲胄

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible049Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 49;

    public override decimal GetAllyDefenseBonus(BlackFlowSpireCollectible owned) => 0.5m;
}
