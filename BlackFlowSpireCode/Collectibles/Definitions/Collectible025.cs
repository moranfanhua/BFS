// 至宝指环

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible025Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 25;

    public override decimal ModifyBattleGold(decimal amount) => amount * 1.5m;
}
