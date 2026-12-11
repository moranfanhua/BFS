// 树海贵宾套餐

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible216Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 216;

    public override (decimal Life, decimal Attack) GetPlayerBonuses(int partCount, long appraisal) =>
        (Math.Min(appraisal / 5, 50) * 0.03m, 0m);
}
