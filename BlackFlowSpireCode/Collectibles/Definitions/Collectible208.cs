// 厄运火杆

using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible208Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 208;
    public override bool IsSpecialSource => true;

    public override int GetSpecialVictoryAttackSpeed(BlackFlowSpireSpecialEncounter encounter) =>
        encounter == BlackFlowSpireSpecialEncounter.Resident ? 10 : 0;

    public override decimal GetSpecialEnemyLifeMultiplier(BlackFlowSpireSpecialEncounter encounter) =>
        encounter == BlackFlowSpireSpecialEncounter.Resident ? 0.6m : 1m;
}
