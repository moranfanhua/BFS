// 锈蚀的铁锤

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible194Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 194;

    public override decimal ModifyShopPrice(decimal price) => price / 2m;
}
