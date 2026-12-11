// 金酒之杯

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible192Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 192;

    public override decimal GetGoldSpeedBonus(int originium) => 7m * (originium / 5);
}
