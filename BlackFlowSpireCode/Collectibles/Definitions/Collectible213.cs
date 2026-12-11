// “鸡尾酒针”

using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible213Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 213;

    public override int GetSpecialVictoryAttackSpeed(BlackFlowSpireSpecialEncounter encounter) =>
        encounter == BlackFlowSpireSpecialEncounter.Hunt ? 20 : 0;
}
