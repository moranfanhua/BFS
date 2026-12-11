// “剑锤”

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible112Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 112;

    public override decimal GetAllyDefenseBonus(BlackFlowSpireCollectible owned) => 0.5m;

    public override decimal GetAllyLifeBonus(BlackFlowSpireCollectible owned, bool hasShield) => 0.5m;

    public override decimal GetAllyAttackBonus(BlackFlowSpireCollectible owned) => 0.5m;

    public override int GetFirstTurnDrawPenalty() => 2;
}
