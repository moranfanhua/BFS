// 悲伤的红

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible199Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 199;

    public override (decimal Life, decimal Attack) GetPlayerBonuses(int partCount, long appraisal)
    {
        var bonus = partCount * 0.08m;
        return (bonus, bonus);
    }
}
