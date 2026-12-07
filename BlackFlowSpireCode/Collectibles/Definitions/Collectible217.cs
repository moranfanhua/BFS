// 《去踏足》

using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible217Behavior : BlackFlowSpireCollectibleBehavior
{
    private static readonly int[] SurveyRewards = [15, 20, 30, 40, 50];

    public override int Number => 217;
    public override bool IsSpecialSource => true;

    public override int GetSurveyReward(BlackFlowSpireMap map, BlackFlowSpireCollectibleInventory collectibles) =>
        map.ActIndex >= 0 && map.ActIndex < SurveyRewards.Length
        && !collectibles.RewardedFloors.Contains(map.ActIndex)
        && map.Nodes.All(node => node.Revealed) ? SurveyRewards[map.ActIndex] : 0;
}
