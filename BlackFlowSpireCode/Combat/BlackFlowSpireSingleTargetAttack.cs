using BlackFlowSpire.Enemies;
using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Ui;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Utils;

namespace BlackFlowSpire.Combat;

internal sealed class BlackFlowSpireSingleTargetAttack : MoveState
{
    private readonly TargetedIntent _intent;

    internal BlackFlowSpireSingleTargetAttack(BlackFlowSpireEnemyModel monster, string id, Func<decimal> damage,
        BlackFlowSpireEnemyTargetRule rule, int hits, Action<AttackCommand>? presentation, Func<decimal>? splashDamage = null)
        : this(id, new TargetedIntent(monster, id, damage, rule, hits, presentation, splashDamage))
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hits);
        if (!Enum.IsDefined(rule)) throw new ArgumentOutOfRangeException(nameof(rule));
    }

    private BlackFlowSpireSingleTargetAttack(string id, TargetedIntent intent) : base(id, intent.Execute, intent) => _intent = intent;

    // Forced moves enter here before the native intent refresh. The initial move is also prepared after RollMove.
    public override void OnEnterState() => Prepare();

    public override void OnExitState()
    {
        base.OnExitState();
        _intent.ClearLock();
    }

    internal void Prepare() => _intent.Prepare();

    private sealed class TargetedIntent : AttackIntent
    {
        private readonly BlackFlowSpireEnemyModel _monster;
        private readonly string _moveId;
        private readonly BlackFlowSpireEnemyTargetRule _rule;
        private readonly Action<AttackCommand>? _presentation;
        private readonly Func<decimal>? _splashDamage;
        private uint? _lockedId;
        private (uint? Left, uint? Right) _lockedNeighbors;
        private bool _hasPrepared;
        private int _lockNumber;

        internal TargetedIntent(BlackFlowSpireEnemyModel monster, string moveId, Func<decimal> damage,
            BlackFlowSpireEnemyTargetRule rule, int hits, Action<AttackCommand>? presentation, Func<decimal>? splashDamage)
        {
            _monster = monster;
            _moveId = moveId;
            _rule = rule;
            _presentation = presentation;
            _splashDamage = splashDamage;
            DamageCalc = damage;
            Repeats = hits;
        }

        public override int Repeats { get; }

        internal void ClearLock()
        {
            _hasPrepared = false;
            _lockedId = null;
            _lockedNeighbors = default;
        }

        internal void Prepare()
        {
            if (_hasPrepared || _monster.Creature is not { CombatId: uint attackerId, CombatState: { } combat }) return;
            _hasPrepared = true;
            var seed = BlackFlowSpireEncounterFactory.TryGetFixedSetup(combat.Encounter, out var setup)
                ? setup.Seed : combat.RunState.Rng.Seed;
            // Combat IDs are assigned by the replicated combat state, independent of local visual order.
            var stream = FormattableString.Invariant($"enemy-target/{attackerId}/{_moveId}/{_lockNumber++}");
            var random = new StableRandom(FormattableString.Invariant($"{seed}"), combat.RunState.CurrentActIndex, stream);
            var candidates = BlackFlowSpireEnemyTargeting.IncludesSummons(_rule) ? combat.Allies : combat.PlayerCreatures;
            _lockedId = BlackFlowSpireEnemyTargeting.Select(candidates.Where(candidate => candidate.CombatId.HasValue && candidate.IsHittable)
                .Select(candidate => (candidate.CombatId!.Value, candidate.CurrentHp)), _rule, random);

            if (_splashDamage == null || _lockedId is not uint targetId) return;
            // The local client reorders the player visuals. Run seats are shared among all peers.
            IEnumerable<Creature> seats = combat.RunState.Players.Count > 0
                ? combat.RunState.Players.Select(player => player.Creature)
                : combat.PlayerCreatures.OrderBy(player => player.CombatId);
            var seatIds = seats.Select(player => player.CombatState == combat && player.IsHittable ? player.CombatId : null).ToArray();
            _lockedNeighbors = BlackFlowSpireEnemyTargeting.AdjacentPlayerSeats(seatIds, targetId);
        }

        private Creature? Resolve(Creature owner) => Resolve(owner, _lockedId);

        private static Creature? Resolve(Creature owner, uint? id) =>
            owner.CombatState?.GetCreature(id) is { IsHittable: true } target ? target : null;

        private IEnumerable<Creature> ResolveNeighbors(Creature owner)
        {
            if (Resolve(owner, _lockedNeighbors.Left) is { } left) yield return left;
            if (Resolve(owner, _lockedNeighbors.Right) is { } right) yield return right;
        }

        internal async Task Execute(IReadOnlyList<Creature> _)
        {
            Prepare();
            var target = Resolve(_monster.Creature);
            if (target == null) return;
            var attack = DamageCmd.Attack(DamageCalc!()).WithHitCount(Repeats);
            BlackFlowSpireMonsterAttackTargetPatch.SetTarget(attack, target);
            attack.FromMonster(_monster);
            if (attack.SingleTarget != target) throw new InvalidOperationException("The targeted monster attack patch was not applied.");
            _presentation?.Invoke(attack);
            if (_splashDamage == null)
            {
                await attack.Execute(null);
                return;
            }

            var context = new BlockingPlayerChoiceContext();
            // Resolve and record the splash inside the primary attack so the salvo runs attack hooks once.
            attack.BeforeDamage(async () =>
            {
                var targets = ResolveNeighbors(_monster.Creature).Select(neighbor => new DamageTargetData(neighbor)
                {
                    hitVfx = attack.HitVfx,
                    playVfxOnCreatureCenter = true
                }).ToArray();
                if (targets.Length > 0)
                    attack.AddResultsInternal(await CreatureCmd.Damage(context, targets, _splashDamage(),
                        attack.DamageProps, _monster.Creature, null, null));
            });
            await attack.Execute(context);
        }

        private static int DamageAgainst(Creature owner, Creature target, decimal amount) => Math.Max(0, (int)Hook.ModifyDamage(
            owner.CombatState!.RunState, owner.CombatState, target, owner, amount, ValueProp.Move,
            null, null, ModifyDamageHookType.All, CardPreviewMode.None, out _));

        public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner) =>
            Resolve(owner) is { } target ? DamageAgainst(owner, target, DamageCalc!()) * Repeats : 0;

        public override LocString GetIntentLabel(IEnumerable<Creature> targets, Creature owner)
        {
            var target = Resolve(owner);
            if (target == null) return new LocString("intents", "FORMAT_EMPTY");
            var label = new LocString("intents", Repeats == 1 ? "FORMAT_DAMAGE_SINGLE" : "FORMAT_DAMAGE_MULTI");
            label.Add("Damage", DamageAgainst(owner, target, DamageCalc!()));
            label.Add("Repeat", Repeats);
            return label;
        }

        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var target = Resolve(owner);
            if (target == null) return BlackFlowSpireLocalization.CreateLocString("UI.TARGETED_ATTACK.lost");
            var splash = _splashDamage == null ? [] : ResolveNeighbors(owner).Select(neighbor =>
            {
                var hit = BlackFlowSpireLocalization.CreateLocString("UI.TARGETED_ATTACK.splash_hit");
                hit.Add("Target", neighbor.Name);
                hit.Add("Damage", DamageAgainst(owner, neighbor, _splashDamage()));
                return hit.GetFormattedText();
            }).ToArray();
            var description = BlackFlowSpireLocalization.CreateLocString(splash.Length > 0 ? "UI.TARGETED_ATTACK.splash"
                : Repeats == 1 ? "UI.TARGETED_ATTACK.single" : "UI.TARGETED_ATTACK.multi");
            description.Add("Target", target.Name);
            description.Add("Damage", DamageAgainst(owner, target, DamageCalc!()));
            description.Add("Repeat", Repeats);
            if (splash.Length > 0) description.Add("Splash", string.Join(", ", splash));
            return description;
        }
    }
}

[HarmonyPatch(typeof(MonsterModel), nameof(MonsterModel.RollMove))]
internal static class BlackFlowSpirePrepareTargetedMovePatch
{
    private static void Postfix(MonsterModel __instance)
    {
        if (__instance.NextMove is BlackFlowSpireSingleTargetAttack move) move.Prepare();
    }
}

[HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.TargetingAllOpponents))]
internal static class BlackFlowSpireMonsterAttackTargetPatch
{
    private static readonly AttachedState<AttackCommand, Creature> Targets = new();

    internal static void SetTarget(AttackCommand attack, Creature target) => Targets.Set(attack, target);

    private static bool Prefix(AttackCommand __instance, ref AttackCommand __result)
    {
        if (!Targets.TryRemove(__instance, out var target)) return true;
        __result = __instance.Targeting(target);
        return false;
    }
}
