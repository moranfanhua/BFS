// 同行者

using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible207Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 207;

    public override decimal GetEmployDeploymentMultiplier() => 1.4m;

    public override int ModifyEmployHirePrice(int price) => price / 2;

    public override BlackFlowSpireGenerationOptions ModifyGenerationOptions(BlackFlowSpireGenerationOptions options) =>
        options with { EmployChancePercent = Math.Min(100, options.EmployChancePercent * 2) };
}
