using System.Reflection;
using System.Runtime.CompilerServices;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Stages;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BlackFlowSpire.Integration;

internal static class BlackFlowSpireBattleWaves
{
    private sealed class Progress(IReadOnlyList<BlackFlowSpireBattleWave> waves)
    {
        public IReadOnlyList<BlackFlowSpireBattleWave> Waves { get; } = waves;
        public HashSet<string> Signals { get; } = new(StringComparer.Ordinal);
        public Queue<BlackFlowSpireEnemySlot> Spawns { get; } = new();
        public int NextWave { get; set; }
        public bool IsSpawning { get; set; }
        public bool NativeBlocksClear { get; set; }
        public bool HasPending => NextWave < Waves.Count || Spawns.Count > 0 || IsSpawning;
    }

    private static readonly ConditionalWeakTable<ICombatState, Progress> Battles = new();

    private static Progress? For(ICombatState combat)
    {
        if (Battles.TryGetValue(combat, out var progress)) return progress;
        return BlackFlowSpireEncounterFactory.TryGet(combat.Encounter, out var setup) && setup.Stage!.Waves.Count > 0
            ? Battles.GetValue(combat, _ => new Progress(setup.Stage.Waves)) : null;
    }

    internal static bool IsSpawning(ICombatState combat) =>
        Battles.TryGetValue(combat, out var progress) && progress.IsSpawning;

    internal static void Signal(ICombatState combat, string signal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(signal);
        if (For(combat) is { HasPending: true } progress) progress.Signals.Add(signal);
    }

    internal static bool HoldsVictory(ICombatState combat, bool nativeHoldsVictory)
    {
        if (For(combat) is not { HasPending: true } progress) return false;
        progress.NativeBlocksClear = nativeHoldsVictory;
        return true;
    }

    internal static async Task<bool> AfterWinCheck(Task<bool> original, CombatManager manager, CombatState combat,
        CancellationToken cancellation)
    {
        if (await original) return true;
        if (!CanSpawn()) return false;
        if (For(combat) is not { HasPending: true, IsSpawning: false } progress) return false;

        var spawned = false;
        progress.IsSpawning = true;
        try
        {
            while (CanSpawn() && (progress.Spawns.Count > 0 || TryQueueNextWave(combat, progress)))
            {
                var enemy = progress.Spawns.Peek();
                var monster = ModelDb.GetById<MonsterModel>(ModelId.Deserialize(enemy.MonsterId)).ToMutable();
                // Own the entry before any native spawn hook can reenter the victory check.
                var creature = combat.CreateCreature(monster, CombatSide.Enemy, enemy.Slot);
                progress.Spawns.Dequeue();
                await CreatureCmd.Add(creature);
                spawned = true;
            }
        }
        finally
        {
            progress.IsSpawning = false;
        }

        // A spawn hook can defeat the newest enemies or a player. Let native settlement handle it.
        return spawned && !cancellation.IsCancellationRequested && manager.IsInProgress
            && ReferenceEquals(manager.DebugOnlyGetState(), combat) && await manager.CheckWinCondition();

        bool CanSpawn() => !cancellation.IsCancellationRequested && manager.IsInProgress && !manager.IsAboutToLose
            && ReferenceEquals(manager.DebugOnlyGetState(), combat);
    }

    private static bool TryQueueNextWave(CombatState combat, Progress progress)
    {
        if (progress.NextWave >= progress.Waves.Count) return false;
        var wave = progress.Waves[progress.NextWave];
        var battlefieldClear = !progress.NativeBlocksClear && !combat.Enemies.Any(enemy => enemy.IsAlive && enemy.IsPrimaryEnemy);
        if (!wave.IsReady(combat.RoundNumber, battlefieldClear, progress.Signals)) return false;

        var enemies = wave.Enemies;
        if (combat.Encounter is { HasScene: true } encounter)
        {
            var occupied = combat.Enemies.Where(enemy => enemy.IsAlive).Select(enemy => enemy.SlotName).OfType<string>();
            var placed = wave.PlaceInSlots(encounter.Slots, occupied);
            if (placed == null) return false;
            enemies = placed;
        }
        foreach (var enemy in enemies) progress.Spawns.Enqueue(enemy);
        progress.NextWave++;
        return true;
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ShouldStopCombatFromEnding))]
internal static class BlackFlowSpireBattleWaveVictoryGatePatch
{
    private static void Postfix(ICombatState combatState, ref bool __result) =>
        __result |= BlackFlowSpireBattleWaves.HoldsVictory(combatState, __result);
}

[HarmonyPatch]
internal static class BlackFlowSpireBattleWaveAdvancePatch
{
    private static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(CombatManager))
        .Single(method => method.Name == nameof(CombatManager.CheckWinCondition) && method.GetParameters().Length == 1);

    private static void Postfix(CombatManager __instance, object __0, ref Task<bool> __result)
    {
        var combat = BlackFlowSpireNativeTurnAccess.State(__0);
        if (BlackFlowSpireEncounterFactory.TryGet(combat.Encounter, out var setup) && setup.Stage!.Waves.Count > 0)
            __result = BlackFlowSpireBattleWaves.AfterWinCheck(__result, __instance, combat, BlackFlowSpireNativeTurnAccess.Token(__0));
    }
}

[HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.GetAssetPaths))]
internal static class BlackFlowSpireBattleWaveAssetsPatch
{
    private static void Postfix(EncounterModel __instance, ref IEnumerable<string> __result)
    {
        if (!BlackFlowSpireEncounterFactory.TryGet(__instance, out var setup) || setup.Stage!.Waves.Count == 0) return;
        __result = __result.Concat(setup.Stage.Waves.SelectMany(wave => wave.Enemies)
            .Select(enemy => enemy.MonsterId).Distinct(StringComparer.Ordinal)
            .SelectMany(id => ModelDb.GetById<MonsterModel>(ModelId.Deserialize(id)).AssetPaths)).Distinct(StringComparer.Ordinal);
    }
}

[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))]
internal static class BlackFlowSpireBattleWaveLayoutPatch
{
    private static readonly Action<NCombatRoom, List<NCreature>, float> PositionEnemies = AccessTools.Method(
        typeof(NCombatRoom), "PositionEnemies").CreateDelegate<Action<NCombatRoom, List<NCreature>, float>>();

    private static void Postfix(NCombatRoom __instance, Creature creature)
    {
        if (!creature.IsEnemy || creature.CombatState is not { Encounter: { HasScene: false } encounter } combat
            || !BlackFlowSpireBattleWaves.IsSpawning(combat)) return;
        var enemies = __instance.CreatureNodes.Where(node => node.Entity.IsEnemy && node.Entity.IsAlive)
            .OrderBy(node => node.Entity.CombatId).ToList();
        PositionEnemies(__instance, enemies, encounter.GetCameraScaling());
        __instance.UpdateCreatureNavigation();
    }
}
