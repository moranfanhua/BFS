// 似曾相识棋盒

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible219Behavior : BlackFlowSpireCollectibleBehavior
{
    private static readonly int[] RecruitsByFloor = [0, 3, 3, 4, 5];

    public override int Number => 219;
    public override bool SupportsGradedUpgrades => true;

    public override int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 1;

    public override int GetChessboxRecruits(int floor) => (uint)floor < RecruitsByFloor.Length ? RecruitsByFloor[floor] : 0;
}
