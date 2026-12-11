using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Enemies;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Stages;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Topia;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Utils;

namespace BlackFlowSpire.Integration;

// Keep the native concrete type: several encounters cast themselves in monster
// scripts or provide special slots/scenes. Only the new mutable instance is tagged.
internal static class BlackFlowSpireEncounterFactory
{
    private static readonly AccessTools.FieldRef<EncounterModel, Rng?> EncounterRng =
        AccessTools.FieldRefAccess<EncounterModel, Rng?>("_rng");
    private static readonly AccessTools.FieldRef<EncounterModel, IReadOnlyList<(MonsterModel, string?)>?> Formation =
        AccessTools.FieldRefAccess<EncounterModel, IReadOnlyList<(MonsterModel, string?)>?>("_monstersWithSlots");
    private static readonly AttachedState<EncounterModel, BlackFlowSpireCombatSetup> Context = new();

    public static BlackFlowSpireCombatSetup CreateSetup(IRunState state, BlackFlowSpireStageSnapshot stage, ulong seed)
    {
        var frozen = stage.Copy();
        var version = BlackFlowSpireStageCatalog.Get(frozen.StageId).GetVersion(frozen.Variant);
        var encounter = ModelDb.GetById<EncounterModel>(ModelId.Deserialize(frozen.SourceEncounterId)).ToMutable();
        EncounterRng(encounter) = new Rng(seed);
        encounter.GenerateMonstersWithSlots(state);
        var original = encounter.MonstersWithSlots.Select(item => GetFormationSlot(item.Item1, item.Item2)).ToArray();
        var desired = version.BuildFormation(Array.AsReadOnly(original), seed)?.ToArray()
            ?? throw new InvalidDataException("Stage code returned a null enemy formation.");
        version.ValidateFormation(desired);
        frozen.Waves = version.BuildWaves(seed)?.ToList()
            ?? throw new InvalidDataException("Stage code returned null reinforcement waves.");
        frozen.Validate();
        frozen.Waves = frozen.Waves.Select(wave => wave.Copy()).ToList();
        ValidateWaves(encounter, frozen);
        frozen.UsesCustomFormation = !original.SequenceEqual(desired);
        // Resolve added monsters now, while generating the map rather than when
        // the player eventually enters the node.
        if (frozen.UsesCustomFormation) ReplaceFormation(encounter, desired);
        return new()
        {
            EncounterId = frozen.SourceEncounterId, Seed = seed, Stage = frozen, Enemies = desired.ToList()
        };
    }

    public static EncounterModel Create(IRunState? state, BlackFlowSpireCombatSetup setup)
    {
        var encounter = ModelDb.GetById<EncounterModel>(ModelId.Deserialize(setup.EncounterId)).ToMutable();
        Prepare(encounter, state, setup);
        return encounter;
    }

    public static void Prepare(EncounterModel encounter, IRunState? state, BlackFlowSpireCombatSetup setup)
    {
        if (!encounter.IsMutable || encounter.Id.ToString() != setup.EncounterId)
            throw new InvalidDataException("Saved encounter does not match the native instance.");
        setup.Stage?.Validate();
        if (setup.Stage is { } snapshot)
        {
            BlackFlowSpireStageRoomTypePatch.EnsurePatched(encounter.GetType());
            BlackFlowSpireStageMonsterAssetsPatch.EnsurePatched(encounter.GetType());
            if (snapshot.SourceEncounterId != setup.EncounterId)
                throw new InvalidDataException("Saved stage does not match its source encounter.");
            if (snapshot.UseGenericEnemyLayout) BlackFlowSpireStageGenericLayoutPatch.EnsurePatched(encounter.GetType());
            ValidateWaves(encounter, snapshot);
        }
        if (setup.Stage != null || setup.Special != BlackFlowSpireSpecialEncounter.None)
            Context.Set(encounter, Copy(setup));
        EncounterRng(encounter) = new Rng(setup.Seed);
        if (!encounter.HaveMonstersBeenGenerated && state != null)
            encounter.GenerateMonstersWithSlots(state);
        if (encounter.HaveMonstersBeenGenerated)
        {
            ApplyFixedFormation(encounter);
            var actual = encounter.MonstersWithSlots.Select(item => GetFormationSlot(item.Item1, item.Item2)).ToArray();
            if (!actual.SequenceEqual(setup.Enemies))
                throw new InvalidDataException("The native encounter no longer matches the saved enemy formation.");
            if (setup.Stage is { } stage)
                BlackFlowSpireStageCatalog.Get(stage.StageId).GetVersion(stage.Variant).ValidateFormation(actual);
        }
    }

    private static void ValidateWaves(EncounterModel encounter, BlackFlowSpireStageSnapshot stage)
    {
        if (stage.Waves.Count == 0) return;
        var usesSlots = !stage.UseGenericEnemyLayout && encounter.HasScene;
        foreach (var wave in stage.Waves)
        {
            if (usesSlots && wave.Enemies.Count > encounter.Slots.Count)
                throw new InvalidDataException($"A wave in {stage.VersionId} exceeds the number of encounter slots.");
            foreach (var enemy in wave.Enemies)
            {
                if (enemy.Slot != null && (!usesSlots || !encounter.Slots.Contains(enemy.Slot, StringComparer.Ordinal)))
                    throw new InvalidDataException($"Invalid reinforcement slot '{enemy.Slot}' in {stage.VersionId}.");
                _ = GetDisguise(enemy, GetMonster(enemy.MonsterId));
            }
        }
    }

    internal static void ApplyFixedFormation(EncounterModel encounter)
    {
        if (encounter.HaveMonstersBeenGenerated && TryGetFixedSetup(encounter, out var setup)
            && (setup.Stage?.UsesCustomFormation == true || setup.Special == BlackFlowSpireSpecialEncounter.Hunt))
            ReplaceFormation(encounter, setup.Enemies);
    }

    private static void ReplaceFormation(EncounterModel encounter, IReadOnlyList<BlackFlowSpireEnemySlot> desired)
    {
        var native = encounter.MonstersWithSlots.ToList();
        var used = new HashSet<int>();
        var result = new List<(MonsterModel, string?)>();
        foreach (var enemy in desired)
        {
            // Reuse matching generated models to keep native setup flags, such
            // as the middle inklet or the front nibbit. Added enemies are fresh.
            var match = Enumerable.Range(0, native.Count).FirstOrDefault(index => !used.Contains(index)
                && native[index].Item1.Id.ToString() == enemy.MonsterId && native[index].Item2 == enemy.Slot, -1);
            if (match < 0)
                match = Enumerable.Range(0, native.Count).FirstOrDefault(index => !used.Contains(index)
                    && native[index].Item1.Id.ToString() == enemy.MonsterId, -1);
            MonsterModel monster;
            if (match >= 0) { used.Add(match); monster = native[match].Item1; }
            else monster = GetMonster(enemy.MonsterId).ToMutable();
            ConfigureDisguise(monster, enemy);
            result.Add((monster, enemy.Slot));
        }
        Formation(encounter) = result;
    }

    private static BlackFlowSpireEnemySlot GetFormationSlot(MonsterModel monster, string? slot) =>
        new(monster.Id.ToString(), slot, (monster as HollowPlant)?.ConfiguredDisguiseId);

    internal static MonsterModel CreateFormationMonster(BlackFlowSpireEnemySlot enemy)
    {
        var monster = GetMonster(enemy.MonsterId).ToMutable();
        ConfigureDisguise(monster, enemy);
        return monster;
    }

    internal static IEnumerable<MonsterModel> FormationAssetModels(BlackFlowSpireEnemySlot enemy)
    {
        var monster = GetMonster(enemy.MonsterId);
        yield return monster;
        if (GetDisguise(enemy, monster) is { } disguise) yield return disguise;
    }

    private static void ConfigureDisguise(MonsterModel monster, BlackFlowSpireEnemySlot enemy)
    {
        var disguise = GetDisguise(enemy, monster);
        if (monster is HollowPlant plant) plant.ConfigureDisguise(disguise);
    }

    private static BlackFlowSpireDisguiseTarget? GetDisguise(BlackFlowSpireEnemySlot enemy, MonsterModel monster)
    {
        if (enemy.DisguiseMonsterId is not { } id) return null;
        if (monster is not HollowPlant || string.IsNullOrWhiteSpace(id) || GetMonster(id) is not BlackFlowSpireDisguiseTarget target)
            throw new InvalidDataException($"Invalid disguise '{id}' for '{enemy.MonsterId}'.");
        return target;
    }

    private static MonsterModel GetMonster(string id) => ModelDb.GetById<MonsterModel>(ModelId.Deserialize(id));

    public static bool TryGet(EncounterModel? encounter, out BlackFlowSpireCombatSetup setup) =>
        TryGetFixedSetup(encounter, out setup) && setup.Stage != null;

    internal static bool TryGetFixedSetup(EncounterModel? encounter, out BlackFlowSpireCombatSetup setup)
    {
        setup = null!;
        return encounter != null && Context.TryGetValue(encounter, out setup!);
    }

    internal static BlackFlowSpireSpecialEncounter SpecialKind(EncounterModel? encounter) =>
        TryGetFixedSetup(encounter, out var setup) ? setup.Special : BlackFlowSpireSpecialEncounter.None;

    public static BlackFlowSpireCombatSetup Copy(BlackFlowSpireCombatSetup setup) => new()
    {
        EncounterId = setup.EncounterId, Seed = setup.Seed, Enemies = setup.Enemies.ToList(),
        Stage = setup.Stage?.Copy(), Special = setup.Special
    };

    public static void ScaleCreatedEnemy(Creature creature)
    {
        if (creature.Side != CombatSide.Enemy || creature.Monster == null || creature.CombatState is not { } combat) return;
        var hp = creature.MaxHp;
        var scaledByStage = TryGet(combat.Encounter, out var setup);
        if (scaledByStage)
        {
            var summoned = !combat.Encounter!.MonstersWithSlots.Any(item => ReferenceEquals(item.Item1, creature.Monster));
            hp = setup.Stage!.Balance.ScaleHealth(hp, creature.Monster.Id.ToString(), summoned);
        }
        if (combat.RunState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run))
        {
            var collectibles = BlackFlowSpireCollectibleService.GetInventory(run);
            var multiplier = BlackFlowSpireCollectibleRules.EnemyLife(collectibles, run.CurrentActIndex)
                * BlackFlowSpireCollectibleRules.SpecialEnemyLifeMultiplier(collectibles, SpecialKind(combat.Encounter));
            var map = BlackFlowSpireGenerationService.GetActiveMap(run);
            var (practopia, level) = BlackFlowSpireTopiaRules.GetCurrentPractopia(map);
            if (practopia != null) multiplier *= practopia.GetEnemyLifeMultiplier(level);
            if (map is { Utopias.Count: > 0 }) multiplier *= BlackFlowSpireTopiaCombat.EnemyStatMultiplier(run, map);
            if (multiplier != 1m)
            {
                hp = Math.Max(1, (int)decimal.Round(hp * multiplier, 0, MidpointRounding.AwayFromZero));
                scaledByStage = true;
            }
        }
        if (!scaledByStage) return;
        creature.SetMaxHpInternal(hp);
        creature.SetCurrentHpInternal(hp);
    }
}
