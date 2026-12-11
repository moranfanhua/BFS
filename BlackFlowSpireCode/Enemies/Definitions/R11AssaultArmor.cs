using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class R11AssaultArmor : BlackFlowSpireEnemyModel
{
    private const int HeavyAttackRound = 3;
    private const int BarrageDamage = 12;
    private const int BreachDamage = 24;
    private const string BarrageId = "BARRAGE_MOVE";
    private const string BreachId = "BREACH_MOVE";
    private static readonly MonsterAssetProfile Visuals = ContentAssetProfiles.Monster("axebot");

    public override string SourceEnemyId => "enemy_1256_lyacpa";
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("ENEMIES.R11_ASSAULT_ARMOR.name");
    public override int MinInitialHp => 100;
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => Visuals;
    public override bool HasDeathSfx => false;

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) => ModelDb.Monster<Axebot>().GenerateAnimator(controller);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var barrage = new MoveState(BarrageId, Barrage, new SingleAttackIntent(BarrageDamage));
        var breach = SingleTargetAttack(BreachId, () => BreachDamage, presentation: attack =>
            attack.WithAttackerAnim("uppercut", 0.8f).WithHitFx("vfx/vfx_attack_blunt"));
        return ChangeAttackAtRound(barrage, breach, HeavyAttackRound);
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        UpdateRoundAttack(combatState, HeavyAttackRound, BarrageId, BreachId);

    private Task Barrage(IReadOnlyList<Creature> _) => DamageCmd.Attack(BarrageDamage).FromMonster(this)
        .WithAttackerAnim("Attack", 0.35f).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
}
