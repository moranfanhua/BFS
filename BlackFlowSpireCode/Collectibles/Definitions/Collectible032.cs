// 襁褓天马

using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible032Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 32;
    public override bool IsSpecialSource => true;

    public override BlackFlowSpireGenerationOptions ModifyGenerationOptions(BlackFlowSpireGenerationOptions options) =>
        options with { InitialActionPoints = checked(options.InitialActionPoints + 1) };
}
