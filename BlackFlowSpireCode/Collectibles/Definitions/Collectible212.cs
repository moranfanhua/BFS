// 装饰性佯谬

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible212Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 212;

    public override bool ReimbursesPartDiscard => true;

    public override int GetPartDiscardGold(int saleGold) => saleGold / 2;
}
