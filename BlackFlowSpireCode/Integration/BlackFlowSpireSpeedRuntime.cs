using System.Runtime.CompilerServices;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Topia;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Integration;

public static class BlackFlowSpireSpeedRuntime
{
    private sealed class BattleClock
    {
        public BlackFlowSpireActionTimeline Timeline { get; } = new();
        public decimal GoldSpeedBonus { get; set; }
        public int TopiaSpeedBonus { get; set; }
        public HashSet<Creature> PreparedIntents { get; } = [];
        public Queue<Func<Task>> EnemyActions { get; } = [];
    }

    private static readonly ConditionalWeakTable<CombatState, BattleClock> Clocks = new();
    public static bool IsEnabled(CombatState state) => BlackFlowSpireSpeedIntentPatch.Available
        && state.RunState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run);
    public static BlackFlowSpireActionTimeline GetTimeline(CombatState state) => GetClock(state).Timeline;
    private static BattleClock GetClock(CombatState state) => Clocks.GetValue(state, static _ => new BattleClock());

    public static void SetSpeed(CombatState state, CombatSide side, decimal speed)
    {
        if (!IsEnabled(state)) throw new InvalidOperationException("The forest speed system is not active for this combat.");
        GetTimeline(state).SetSpeed(ToTimelineSide(side), speed);
    }

    public static void AddSpeed(CombatState state, CombatSide side, decimal amount)
    {
        var clock = GetTimeline(state);
        SetSpeed(state, side, (side == CombatSide.Player ? clock.PlayerSpeed : clock.EnemySpeed) + amount);
    }

    internal static void BeginCombat(CombatState state, decimal playerSpeedBonus)
    {
        if (!IsEnabled(state) || state.RunState is not RunState run) return;
        var clock = GetClock(state);
        if (clock.Timeline.Started) return;
        clock.GoldSpeedBonus = GoldSpeedBonus(state);
        clock.TopiaSpeedBonus = TopiaSpeedBonus(state);
        var collectibles = BlackFlowSpireCollectibleService.GetInventory(run);
        var collectibleBonus = BlackFlowSpireCollectibleRules.AllySpeedBonus(collectibles) + (decimal)collectibles.SpecialVictoryAttackSpeed;
        clock.Timeline.SetSpeed(BlackFlowSpireActionSide.Player,
            clock.Timeline.PlayerSpeed + playerSpeedBonus + clock.GoldSpeedBonus + clock.TopiaSpeedBonus + collectibleBonus);
        state.CurrentSide = ToCombatSide(clock.Timeline.Start());
        if (state.CurrentSide == CombatSide.Enemy)
        {
            // Vanilla initializes its counters for a player-first battle. An
            // enemy-first schedule must still call the first player turn "1".
            state.RoundNumber = 0;
            foreach (var player in state.Players)
                AccessTools.PropertySetter(player.PlayerCombatState!.GetType(), "TurnNumber").Invoke(player.PlayerCombatState, [0]);
        }
    }

    internal static void RefreshTopiaSpeed(CombatState state)
    {
        if (!IsEnabled(state) || !CombatManager.Instance.IsInProgress
            || !Clocks.TryGetValue(state, out var clock) || !clock.Timeline.Started) return;
        var bonus = TopiaSpeedBonus(state);
        if (bonus == clock.TopiaSpeedBonus) return;
        AddSpeed(state, CombatSide.Player, bonus - clock.TopiaSpeedBonus);
        clock.TopiaSpeedBonus = bonus;
    }

    private static int TopiaSpeedBonus(CombatState state) =>
        BlackFlowSpireGenerationService.GetActiveMap(state.RunState as RunState) is { Utopias.Count: > 0 } map
            ? BlackFlowSpireTopiaRules.GetAllySpeedBonus(map, state.Allies.Count(creature => creature.IsAlive) > 1) : 0;

    internal static void RefreshGoldSpeed(CombatState state)
    {
        if (!IsEnabled(state) || !CombatManager.Instance.IsInProgress
            || !Clocks.TryGetValue(state, out var clock) || !clock.Timeline.Started) return;
        var bonus = GoldSpeedBonus(state);
        if (bonus == clock.GoldSpeedBonus) return;
        AddSpeed(state, CombatSide.Player, bonus - clock.GoldSpeedBonus);
        clock.GoldSpeedBonus = bonus;
    }

    private static decimal GoldSpeedBonus(CombatState state) =>
        state.RunState is RunState run && BlackFlowSpireTeam.Owner(run) is { } owner
            ? BlackFlowSpireCollectibleRules.GoldSpeedBonus(BlackFlowSpireCollectibleService.GetInventory(run),
                owner.Gold / BlackFlowSpirePartService.GoldPerOriginium) : 0m;

    public static CombatSide PreviewNextSide(CombatState state)
    {
        if (!IsEnabled(state)) throw new InvalidOperationException("The forest speed system is not active for this combat.");
        // Query the same native extra-turn rule used when the turn actually
        // ends. Previewing must not advance the clock or consume that effect.
        if (state.CurrentSide == CombatSide.Player && state.Players.Any(player => Hook.ShouldTakeExtraTurn(state, player, out _)))
            return CombatSide.Player;
        return ToCombatSide(GetTimeline(state).Preview(1)[0]);
    }

    internal static CombatSide NextSide(CombatState state, bool extraPlayerTurn)
    {
        var clock = GetClock(state);
        if (state.CurrentSide == CombatSide.Enemy) clock.PreparedIntents.Clear();
        return ToCombatSide(clock.Timeline.CompleteTurn(extraPlayerTurn));
    }

    internal static void BeforeTurnStart(CombatState state)
    {
        if (!IsEnabled(state) || !CombatManager.Instance.IsInProgress) return;
        var clock = GetClock(state);
        if (!clock.Timeline.Started) return;
        if (state.CurrentSide == CombatSide.Enemy)
            foreach (var enemy in state.Enemies)
                if (clock.PreparedIntents.Add(enemy)) enemy.PrepareForNextTurn(state.PlayerCreatures);
    }

    // Only the native player-start preparation call is redirected here; monster
    // scripts remain free to deliberately change their intent during a turn.
    internal static void PrepareEnemyIntentForPlayerTurn(Creature enemy, IEnumerable<Creature> targets, bool rollNewMove)
    {
        if (enemy.CombatState is not CombatState state || !IsEnabled(state))
        {
            enemy.PrepareForNextTurn(targets, rollNewMove);
            return;
        }
        enemy.PrepareForNextTurn(targets, GetClock(state).PreparedIntents.Add(enemy) && rollNewMove);
    }

    internal static void RememberSpawnedEnemyIntent(CombatState state, Creature enemy)
    {
        // Native AfterCreatureAdded already rolls the intent of enemies spawned
        // during a player turn. Do not reroll it at the next scheduled turn.
        if (IsEnabled(state) && CombatManager.Instance.IsInProgress && state.CurrentSide == CombatSide.Player
            && enemy.IsEnemy && GetTimeline(state).Started) GetClock(state).PreparedIntents.Add(enemy);
    }

    internal static Func<Task>? DeferEnemyAction(CombatState state, Func<Task>? action)
    {
        if (!IsEnabled(state)) return action;
        var actions = GetClock(state).EnemyActions;
        if (action != null) actions.Enqueue(action);
        if (state.CurrentSide == CombatSide.Player || actions.Count == 0) return null;
        var pending = actions.ToArray();
        actions.Clear();
        return async () => { foreach (var callback in pending) await callback(); };
    }

    internal static BlackFlowSpireActionSide ToTimelineSide(CombatSide side) => side == CombatSide.Player ? BlackFlowSpireActionSide.Player : BlackFlowSpireActionSide.Enemy;
    internal static CombatSide ToCombatSide(BlackFlowSpireActionSide side) => side == BlackFlowSpireActionSide.Player ? CombatSide.Player : CombatSide.Enemy;
}
