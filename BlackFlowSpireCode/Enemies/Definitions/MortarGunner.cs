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
public class MortarGunner : BlackFlowSpireDisguiseTarget
{
    private static readonly MonsterAssetProfile Visuals = ContentAssetProfiles.Monster("turret_operator");

    public override string SourceEnemyId => "enemy_1024_mortar";
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("ENEMIES.MORTAR_GUNNER.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => Visuals;
    public override bool HasDeathSfx => false;

    protected virtual int DirectDamage => 12;
    protected virtual int SplashDamage => 4;

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) => ModelDb.Monster<TurretOperator>().GenerateAnimator(controller);

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var shell = actor.AdjacentSplashAttack("MORTAR_SHELL_MOVE", () => DirectDamage, () => SplashDamage,
            attack => attack.WithAttackerAnim("Attack", 0.4f).WithHitFx("vfx/vfx_attack_blunt"));
        shell.FollowUpState = shell;
        return new MonsterMoveStateMachine([shell], shell);
    }
}
