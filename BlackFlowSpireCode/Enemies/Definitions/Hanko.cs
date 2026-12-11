using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class Hanko : BlackFlowSpireEnemyModel
{
    private const int HeavyAttackRound = 3;
    private const int DoubleShotDamage = 12;
    private const int HeavyShotDamage = 28;
    private const string DoubleShotId = "DOUBLE_SHOT_MOVE";
    private const string HeavyShotId = "HEAVY_SHOT_MOVE";
    private static readonly MonsterAssetProfile Visuals = ContentAssetProfiles.Monster("flail_knight");
    private int _lastSmokeRound = -1;

    public override string SourceEnemyId => "enemy_2138_shdbjg";
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("ENEMIES.HANKO.name");
    public override int MinInitialHp => 160;
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => Visuals;
    public override bool HasDeathSfx => false;

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) => ModelDb.Monster<FlailKnight>().GenerateAnimator(controller);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var doubleShot = SingleTargetAttack(DoubleShotId, () => DoubleShotDamage, hits: 2, presentation: attack =>
            attack.WithAttackerAnim("FlailAttack", 0.5f).WithHitFx("vfx/vfx_attack_blunt").OnlyPlayAnimOnce());
        var heavyShot = SingleTargetAttack(HeavyShotId, () => HeavyShotDamage, presentation: attack =>
            attack.WithAttackerAnim("RamAttack", 0.5f).WithHitFx("vfx/vfx_attack_blunt"));
        return ChangeAttackAtRound(doubleShot, heavyShot, HeavyAttackRound);
    }

    public override Task AfterAddedToRoom() => PowerCmd.Apply<IntangiblePower>(new ThrowingPlayerChoiceContext(),
        LivingInCombatIdOrder(CombatState.Enemies), 1m, Creature, null);

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        UpdateRoundAttack(combatState, HeavyAttackRound, DoubleShotId, HeavyShotId);

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        var round = combatState.RoundNumber;
        // Intangible expires at the end of the enemy turn. Apply round-start smoke before players act.
        if (side != CombatSide.Player || !Creature.IsAlive || round == _lastSmokeRound) return;
        _lastSmokeRound = round;

        var seed = BlackFlowSpireEncounterFactory.TryGetFixedSetup(combatState.Encounter, out var setup)
            ? setup.Seed : combatState.RunState.Rng.Seed;
        var random = new StableRandom(FormattableString.Invariant($"{seed}"), combatState.RunState.CurrentActIndex,
            FormattableString.Invariant($"hanko-smoke/{Creature.CombatId}/{round}"));
        var singleSmoke = random.Next(5) == 0;
        var globalSmoke = round >= HeavyAttackRound && random.Next(10) == 0;

        if (singleSmoke)
        {
            var enemies = LivingInCombatIdOrder(combatState.Enemies).Where(enemy => enemy.CanReceivePowers).ToArray();
            if (enemies.Length > 0)
                await PowerCmd.Apply<IntangiblePower>(choiceContext, enemies[random.Next(enemies.Length)], 1m, Creature, null);
        }
        if (globalSmoke)
            await PowerCmd.Apply<IntangiblePower>(choiceContext, LivingInCombatIdOrder(combatState.Creatures), 1m, Creature, null);
    }

    private static Creature[] LivingInCombatIdOrder(IEnumerable<Creature> creatures) =>
        creatures.Where(creature => creature.IsAlive).OrderBy(creature => creature.CombatId).ToArray();
}
