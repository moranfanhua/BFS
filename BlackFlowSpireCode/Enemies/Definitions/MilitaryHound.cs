using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class MilitaryHound : BlackFlowSpireDisguiseTarget
{
    private static readonly MonsterAssetProfile Visuals = ContentAssetProfiles.Monster("two_tailed_rat");

    public override string SourceEnemyId => "enemy_1325_cbgpro";
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("ENEMIES.MILITARY_HOUND.name");
    public override int MinInitialHp => 24;
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => Visuals;
    public override bool HasDeathSfx => false;

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) => ModelDb.Monster<TwoTailedRat>().GenerateAnimator(controller);

    public override void SetupSkins(MegaSprite spine, MegaSkeleton skeleton)
    {
        var skin = spine.NewSkin("military_hound");
        var data = skeleton.GetData();
        skin.AddSkin(data.FindSkin("barnacle1"));
        skin.AddSkin(data.FindSkin("head1"));
        skeleton.SetSkin(skin);
        skeleton.SetSlotsToSetupPose();
    }

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var bite = actor.SingleTargetAttack("BITE_MOVE", () => 7, presentation: attack =>
            attack.WithAttackerAnim("Attack", 0.25f).WithHitFx("vfx/vfx_attack_slash"));
        bite.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite], bite);
    }
}
