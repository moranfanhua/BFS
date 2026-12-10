using System.Globalization;
using System.Text.Json;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Integration;
using BlackFlowSpire.Topia;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Saves;
using STS2RitsuLib;
using STS2RitsuLib.RunData;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    private static RunSavedData<BlackFlowSpireRunData>? _slot;

    internal static void Register()
    {
        _slot ??= RitsuLibFramework.GetRunSavedDataStore(Entry.ModId)
            .Register<BlackFlowSpireRunData>(Entry.ModId + "_maps_v1");
    }

    public static bool IsEnabled(RunState? state) => state != null && _slot != null
        && _slot.TryGet(state, out var data) && data.Enabled;

    internal static BlackFlowSpireMap? GetActiveMap(RunState? state)
    {
        if (state == null || _slot == null || !_slot.TryGet(state, out var data) || !data.Enabled) return null;
        return data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex
            ? portal.Map
            : data.Maps.GetValueOrDefault(state.CurrentActIndex);
    }

    internal static bool IsInPortal(RunState? state) =>
        state != null && _slot != null && _slot.TryGet(state, out var data) && data.Enabled
        && data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex;

    internal static BlackFlowSpirePortalSession? GetActivePortal(RunState? state) =>
        state != null && _slot != null && _slot.TryGet(state, out var data) && data.Enabled
        && data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex
            ? portal : null;

    public static void Enable(RunState state) => _slot!.Modify(state, data => data.Enabled = true);
    internal static BlackFlowSpireRunData TeamData(RunState state) => _slot!.Get(state);
    internal static void SaveTeamChange(RunState state) => _slot!.Set(state, _slot.Get(state));
    internal static ulong? GetTeamOwnerId(RunState state) => _slot!.Get(state).TeamOwnerId;
    internal static long GetCommandId(RunState state) => _slot!.Get(state).TeamCommandId;
    internal static void SetCommandId(RunState state, long id) => _slot!.Modify(state, data => data.TeamCommandId = id);

    public static IReadOnlyList<BlackFlowSpireEmployedCard> GetEmployedCards(RunState state, ulong playerId) =>
        _slot!.Get(state).EmployedCards.GetValueOrDefault(playerId)?.Cards.ToArray() ?? [];

    public static BlackFlowSpireEmployedCard AddEmployedCard(RunState state, ulong playerId, CardModel card) =>
        AddEmployedCard(state, playerId, CaptureCard(card));

    public static int RemoveEmployedCards(RunState state, ulong playerId, IReadOnlyCollection<long> cardIds)
    {
        if (cardIds.Count == 0) return 0;
        var removed = 0;
        _slot!.Modify(state, data =>
            removed = data.EmployedCards.GetValueOrDefault(playerId)?.Remove(cardIds) ?? 0);
        return removed;
    }

    internal static JsonElement CaptureCard(CardModel card) =>
        JsonSerializer.SerializeToElement(card.ToSerializable(), JsonSerializationUtility.Options);

    internal static BlackFlowSpireEmployedCard AddEmployedCard(RunState state, ulong playerId, JsonElement card)
    {
        BlackFlowSpireEmployedCard entry = null!;
        _slot!.Modify(state, data => entry = AddEmployedCard(data, playerId, card));
        return entry;
    }

    private static BlackFlowSpireEmployedCard AddEmployedCard(BlackFlowSpireRunData data, ulong playerId, JsonElement card)
    {
        if (!data.EmployedCards.TryGetValue(playerId, out var inventory))
            data.EmployedCards.Add(playerId, inventory = new());
        return inventory.Add(card);
    }

    internal static BlackFlowSpireRunData CaptureFloor(RunState state)
    {
        GetProgress(state);
        return _slot!.Get(state).ActiveFloor(state.CurrentActIndex);
    }

    internal static void ApplyFloor(RunState state, BlackFlowSpireRunData authoritative)
    {
        var act = state.CurrentActIndex;
        if (authoritative.SchemaVersion != BlackFlowSpireRunData.CurrentSchemaVersion || !authoritative.Enabled
            || !authoritative.Maps.TryGetValue(act, out var map) || map.ActIndex != act || !authoritative.Progress.ContainsKey(act))
            throw new InvalidDataException("Invalid authoritative forest floor.");
        BlackFlowSpireMapValidator.Validate(map);
        var activeMap = map;
        if (authoritative.ActivePortal is { } portal)
        {
            if (portal.SourceActIndex != act)
                throw new InvalidDataException("Invalid authoritative portal floor.");
            BlackFlowSpireMapValidator.Validate(portal.Map);
            activeMap = portal.Map;
        }
        var saved = _slot!.Get(state);
        authoritative.KeepOtherFloors(saved, act);
        _slot.Set(state, authoritative);
        if (state.Map is BlackFlowSpireActMap adapter && adapter.Rebind(activeMap)) return;
        state.Map = new BlackFlowSpireActMap(activeMap);
    }

    public static int GetHope(RunState state) => GetHopeStatus(state).Balance;

    private static ulong LocalPlayerId(RunState state) => (LocalContext.GetMe(state) ?? state.Players.Single()).NetId;

    internal static BlackFlowSpireHope GetHopeStatus(RunState state) => GetHopeStatus(state, LocalPlayerId(state));

    internal static BlackFlowSpireHope GetHopeStatus(RunState state, ulong playerId) => _slot!.Get(state).GetHope(playerId);

    internal static int GetCommandExperience(RunState state) => _slot!.Get(state).CommandExperience;

    internal static int GetHandSizeBonus(RunState state) =>
        _slot != null && _slot.TryGet(state, out var data) && data.Enabled
            ? Math.Min(10, data.RestHandSizeBonus + BlackFlowSpireCommandLevel.FromExperience(data.CommandExperience).HandSizeBonus
                + BlackFlowSpireCollectibleRules.HandSizeBonus(data.Engine.Collectibles))
            : 0;

    // Gains raise both values. Spending reduces only the balance.
    public static bool TryChangeHope(RunState state, int delta, bool replicated = false) =>
        IsEnabled(state) && TryChangeHope(state, LocalPlayerId(state), delta, replicated);

    internal static bool TryChangeHope(RunState state, ulong playerId, int delta, bool replicated = false)
    {
        if (!IsEnabled(state) || (!replicated && BlackFlowSpireTeam.IsGuest)) return false;
        if (delta == 0) return true;
        var changed = false;
        _slot!.Modify(state, data => changed = data.TryChangeHope(playerId, delta));
        if (changed && !replicated) BlackFlowSpireTeam.Publish(state);
        return changed;
    }

    internal static void RefundHope(RunState state, ulong playerId, int amount)
    {
        if (amount == 0 || BlackFlowSpireTeam.IsGuest) return;
        _slot!.Modify(state, data => data.RefundHope(playerId, amount));
        BlackFlowSpireTeam.Publish(state);
    }

    internal static (int Experience, int Hope) GrantCommandExperience(RunState state, int amount)
    {
        if (amount <= 0) return default;
        (int Experience, int Hope) reward = default;
        _slot!.Modify(state, data =>
        {
            var previous = Math.Clamp(data.CommandExperience, 0, BlackFlowSpireCommandLevel.MaximumExperience);
            var next = previous + Math.Min(amount, BlackFlowSpireCommandLevel.MaximumExperience - previous);
            if (previous == next) return;
            var earned = BlackFlowSpireCommandLevel.FromExperience(next).HopeEarned
                - BlackFlowSpireCommandLevel.FromExperience(previous).HopeEarned;
            GrantTeamHope(state, data, earned);
            data.CommandExperience = next;
            reward = (next - previous, earned);
        });
        return reward;
    }

    private static void GrantTeamHope(RunState state, BlackFlowSpireRunData data, int amount) =>
        data.GrantHopeToPlayers(state.Players.Select(player => player.NetId), amount);

    public static BlackFlowSpireDamageMultipliers GetDamageMultipliers(RunState state) => _slot!.Get(state).DamageMultipliers;

    public static void SetDamageMultipliers(RunState state, BlackFlowSpireDamageMultipliers multipliers, bool replicated = false)
    {
        if (!IsEnabled(state) || (!replicated && BlackFlowSpireTeam.IsGuest)) return;
        // Team snapshots apply between battles. A change during an online battle
        // must come from a deterministic effect executed on all peers.
        if (!replicated && BlackFlowSpireTeam.IsOnline && CombatManager.Instance.IsInProgress)
            throw new InvalidOperationException("Changes to damage multipliers during an online battle must be replicated.");
        RestoreDamageMultipliers(state, multipliers);
        if (!replicated) BlackFlowSpireTeam.Publish(state);
    }

    internal static void RestoreDamageMultipliers(RunState state, BlackFlowSpireDamageMultipliers multipliers)
    {
        ArgumentNullException.ThrowIfNull(multipliers);
        _slot!.Modify(state, data => data.DamageMultipliers = multipliers);
    }

    public static decimal GetPlayerLifeMultiplier(RunState state, ulong playerId) =>
        _slot!.Get(state).PlayerLifeMultipliers.GetValueOrDefault(playerId, 1m);

    public static void SetPlayerLifeMultiplier(RunState state, ulong playerId, decimal multiplier)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(multiplier);
        if (!IsEnabled(state) || BlackFlowSpireTeam.IsGuest) return;
        _slot!.Modify(state, data =>
        {
            if (multiplier == 1m) data.PlayerLifeMultipliers.Remove(playerId);
            else data.PlayerLifeMultipliers[playerId] = multiplier;
        });
        BlackFlowSpireTeam.Publish(state);
    }

    internal static (int Current, int Maximum, int Shield) GetTargetLife(RunState state)
    {
        var data = _slot!.Get(state);
        return (data.TargetLife, data.MaxTargetLife, data.TargetShield);
    }

    public static void GrantTargetLife(RunState state, int maxLifeGain = 0, int lifeRestored = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLifeGain);
        ArgumentOutOfRangeException.ThrowIfNegative(lifeRestored);
        if (!IsEnabled(state) || BlackFlowSpireTeam.IsGuest) return;

        _slot!.Modify(state, data => IncreaseTargetLife(data, maxLifeGain, lifeRestored));
        BlackFlowSpireTeam.Publish(state);
    }

    private static void IncreaseTargetLife(BlackFlowSpireRunData data, int maxLifeGain, int lifeRestored)
    {
        data.MaxTargetLife = checked(data.MaxTargetLife + maxLifeGain);
        data.TargetLife = (int)Math.Min(data.MaxTargetLife, (long)data.TargetLife + lifeRestored);
    }

    // A replicated movement reward already runs once on every peer before combat starts.
    public static void GrantTargetShield(RunState state, int amount, bool replicated = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (amount == 0 || !IsEnabled(state) || (!replicated && BlackFlowSpireTeam.IsGuest)) return;
        _slot!.Modify(state, data => data.TargetShield = checked(data.TargetShield + amount));
        if (!replicated) BlackFlowSpireTeam.Publish(state);
    }

    internal static int SettleCombatHealth(RunState state, BlackFlowSpireCombatHealth health, long teamMaxHp) =>
        _slot!.Modify(state, data =>
        {
            var loveGrassCount = data.Engine.NaturalParts.Count(part => part.Kind == BlackFlowSpireNaturalPartKind.LoveGrass);
            var (lifeLost, shieldUsed) = health.GetLosses(teamMaxHp, data.TargetLife, data.TargetShield, loveGrassCount);
            BlackFlowSpireNaturalRules.CombatFinished(data.Engine, targetLifeLost: lifeLost);
            data.TargetLife -= lifeLost;
            data.TargetShield -= shieldUsed;
        }).TargetLife;

    internal static void RecordSpecialVictory(RunState state, BlackFlowSpireSpecialEncounter kind)
    {
        _slot!.Modify(state, data =>
        {
            if (kind == BlackFlowSpireSpecialEncounter.Hunt
                && (!data.Progress.TryGetValue(state.CurrentActIndex, out var progress) || !BlackFlowSpireHuntRules.WinBattle(progress))) return;
            var collectibles = data.Engine.Collectibles;
            collectibles.SpecialVictoryAttackSpeed = checked(collectibles.SpecialVictoryAttackSpeed
                + BlackFlowSpireCollectibleRules.SpecialVictoryAttackSpeed(collectibles, kind));
        });
    }

    internal static void GrantCollectible(RunState state, BlackFlowSpireMap map, BlackFlowSpireCollectible item)
        => _slot!.Modify(state, data => GrantCollectible(state, data, map, item));

    private static void GrantCollectible(RunState state, BlackFlowSpireRunData data, BlackFlowSpireMap map, BlackFlowSpireCollectible item)
    {
        var collectibles = data.Engine.Collectibles;
        if (collectibles.Has(item.Number)) return;
        var reward = BlackFlowSpireCollectibleRules.OnAcquired(item, data.Engine, map);
        var maxLife = checked(data.MaxTargetLife + reward.MaxLife);
        var shield = checked(data.TargetShield + reward.Shield);
        GrantTeamHope(state, data, reward.Hope);
        collectibles.OwnedIds.Add(item.Id);
        data.MaxTargetLife = maxLife;
        data.TargetLife = (int)Math.Min(maxLife, (long)data.TargetLife + reward.Life);
        data.TargetShield = shield;
        collectibles.PendingGold += reward.Originium * BlackFlowSpirePartService.GoldPerOriginium;
        BlackFlowSpireCollectibleRules.RevealMap(map, data.Engine);
    }

    internal static bool TryResolveSacrifice(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        int argument, bool exchange)
    {
        var changed = false;
        _slot!.Modify(state, data =>
        {
            changed = exchange
                ? BlackFlowSpireSacrificeRules.TryExchange(map, progress, data.Engine, argument)
                : BlackFlowSpireSacrificeRules.TryResolve(map, progress, data.Engine, (BlackFlowSpireSacrificeAction)argument, reward =>
                {
                    if (reward.CollectibleId is { } id && BlackFlowSpireCollectibleCatalog.Find(id) is { } collectible)
                        GrantCollectible(state, data, map, collectible);
                    else if (reward.Natural is { } natural) data.Engine.AddNatural(natural);
                    else if (reward.Processed is { } processed) data.Engine.Add(processed);
                    else if (reward.Concept is { } concept) data.Engine.AddConcept(concept);
                    else return false;
                    return true;
                });
            if (!changed) return;
            data.Maps[state.CurrentActIndex] = map;
            data.Progress[state.CurrentActIndex] = progress;
        });
        return changed;
    }

    internal static bool IsTeamLobbyEnabled(StartRunLobby lobby) => _slot!.Lobby.TryGet(lobby, out var data) && data.Enabled;

    internal static void SetTeamLobby(StartRunLobby lobby, bool enabled)
    {
        if (enabled) _slot!.Lobby.Set(lobby, new BlackFlowSpireRunData
        {
            Enabled = true, TeamOwnerId = lobby.NetService.NetId
        });
        else _slot!.Lobby.Remove(lobby);
    }

    public static BlackFlowSpireEngineInventory GetEngine(RunState state) => _slot!.Get(state).Engine;

    internal static void EnterFloor(RunState state)
    {
        var floor = state.CurrentActIndex;
        var engine = GetEngine(state);
        if (engine.LastFloorIndex == floor) return;

        var count = BlackFlowSpireCollectibleRules.ChessboxRecruits(engine.Collectibles, floor);
        var recruits = count > 0 && !BlackFlowSpireTeam.IsGuest ? BlackFlowSpireRuntime.DrawChessboxRecruits(state, count) : [];
        _slot!.Modify(state, data =>
        {
            if (data.Engine.LastFloorIndex == floor) return;
            data.Engine.EnterFloor(floor);
            foreach (var (playerId, card) in recruits)
                AddEmployedCard(data, playerId, card);
        });
    }

    public static BlackFlowSpireFloorTransition? GetFloorTransition(RunState state) => _slot!.Get(state).PendingFloorTransition;
    public static void SetFloorTransition(RunState state, BlackFlowSpireFloorTransition? transition) =>
        _slot!.Modify(state, data => data.PendingFloorTransition = transition);

    internal static void ApplyFloorTransition(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        bool reentering = false)
    {
        if (GetFloorTransition(state) is not { } transition
            || map.ActIndex != transition.SourceActIndex + (reentering ? 0 : 1)) return;
        var actionPoints = checked(map.Options.InitialActionPoints + (reentering ? 0 : transition.ActionPointBonus));
        _slot!.Modify(state, data =>
        {
            if (data.PendingFloorTransition != transition) return;
            GrantTeamHope(state, data, transition.Hope);
            progress.ActionPointsRemaining = actionPoints;
            // On an ordinary transition, EnterFloor has already expired the previous floor's temporary parts.
            data.Engine.Add(transition.Reward);
            data.PendingFloorTransition = null;
        });
    }

    internal static bool TryChooseRest(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireRestChoice choice)
    {
        if (!BlackFlowSpireRestRules.IsPending(map, progress) || progress.RestChoice.HasValue
            || !BlackFlowSpireRestRules.Options(map, map.PositionNodeId).Contains(choice)) return false;

        // Store the reward and its result scene in the same run-data update.
        _slot!.Modify(state, data =>
        {
            switch (choice)
            {
                case BlackFlowSpireRestChoice.MaximumLife:
                    data.MaxTargetLife = checked(data.MaxTargetLife + 3);
                    break;
                case BlackFlowSpireRestChoice.HandSize:
                    data.RestHandSizeBonus = checked(data.RestHandSizeBonus + 1);
                    break;
                case BlackFlowSpireRestChoice.Hope:
                    GrantTeamHope(state, data, 3);
                    break;
                case BlackFlowSpireRestChoice.ActionPoints:
                    progress.ActionPointsRemaining = checked(progress.ActionPointsRemaining + 2);
                    break;
                case BlackFlowSpireRestChoice.PartsCapacity:
                    data.Engine.Capacity = checked(data.Engine.Capacity + 1);
                    break;
            }
            progress.RestChoice = choice;
        });
        return true;
    }

    internal static BlackFlowSpirePartMovementReward? TakeMovementReward(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (progress.PendingPartReward is not { } reward) return null;
        if (reward.ActIndex != map.ActIndex || reward.NodeId != map.PositionNodeId)
            throw new InvalidOperationException("The part reward does not match the movement destination.");
        _slot!.Modify(state, data =>
        {
            GrantTeamHope(state, data, reward.Hope);
            progress.PendingPartReward = null;
        });
        return reward;
    }

    internal static async Task<bool> SettleTopiaTransit(RunState state, BlackFlowSpireExplorationProgress progress)
    {
        var transit = progress.PendingTopiaTransit;
        if (transit == default) return false;
        var owner = transit.OriginiumDelta < 0
            ? BlackFlowSpireTeam.Owner(state) ?? throw new InvalidOperationException("No player owns the transit cost.")
            : null;
        var loss = transit.GoldLoss(owner?.Gold ?? 0, BlackFlowSpirePartService.GoldPerOriginium);
        var goldCommand = Task.CompletedTask;
        _slot!.Modify(state, data =>
        {
            // The native command updates gold and its history synchronously.
            if (loss > 0) goldCommand = PlayerCmd.LoseGold(loss, owner!);
            (data.TargetLife, data.TargetShield) = transit.Apply(data.TargetLife, data.TargetShield, data.Engine);
            progress.PendingTopiaTransit = default;
        });
        await goldCommand;
        if (loss > 0) BlackFlowSpireTeam.RecordGold(state, -loss, owner, lost: true);
        return true;
    }

    public static void ModifyEngine(RunState state, Action<BlackFlowSpireEngineInventory> update) =>
        _slot!.Modify(state, data => update(data.Engine));

    internal static void QueueTopiaGold(RunState state)
    {
        var saved = _slot!.Get(state);
        if (!saved.Progress.Values.Any(progress => progress.PendingTopiaOriginium > 0)
            && !(saved.ActivePortal?.Progress.PendingTopiaOriginium > 0)) return;
        _slot.Modify(state, data =>
        {
            foreach (var progress in data.Progress.Values.Where(progress => progress.PendingTopiaOriginium > 0))
                BlackFlowSpireTopiaRules.QueueCompletionGold(progress, data.Engine.Collectibles, BlackFlowSpirePartService.GoldPerOriginium);
            if (data.ActivePortal is { Progress.PendingTopiaOriginium: > 0 } portal)
                BlackFlowSpireTopiaRules.QueueCompletionGold(portal.Progress, data.Engine.Collectibles, BlackFlowSpirePartService.GoldPerOriginium);
        });
    }

    public static BlackFlowSpireExplorationProgress GetProgress(RunState state)
    {
        var map = GetOrGenerate(state);
        var data = _slot!.Get(state);
        if (data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex)
            return portal.Progress;
        if (!data.Progress.TryGetValue(state.CurrentActIndex, out var progress))
        {
            progress = BlackFlowSpireTravelRules.CreateProgress(map);
            _slot.Modify(state, saved => saved.Progress[state.CurrentActIndex] = progress);
        }
        return progress;
    }

    public static void MarkChanged(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        _slot!.Modify(state, data =>
        {
            if (map.IsPortal && data.ActivePortal is { } portal && portal.SourceActIndex == state.CurrentActIndex)
            {
                portal.Map = map;
                portal.Progress = progress;
                return;
            }
            data.Maps[state.CurrentActIndex] = map;
            data.Progress[state.CurrentActIndex] = progress;
        });
    }

    internal static bool PreparePortal(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (BlackFlowSpireTeam.IsGuest || !BlackFlowSpirePortalRules.IsPending(map, progress)) return false;
        var changed = BlackFlowSpirePortalRules.Prepare(map, progress, GetEngine(state));
        if (changed) MarkChanged(state, map, progress);
        return changed;
    }

    internal static void EnterPortal(RunState state, BlackFlowSpireMap mainMap, BlackFlowSpireExplorationProgress mainProgress,
        BlackFlowSpirePortalSession session)
    {
        BlackFlowSpireEncounterService.Populate(state, session.Map);
        var engine = GetEngine(state);
        BlackFlowSpireNaturalRules.NodesRevealed(engine,
            session.Map.Nodes.Count(node => node.Revealed && node.Kind != BlackFlowSpireNodeKind.Empty));
        BlackFlowSpireCollectibleRules.RevealMap(session.Map, engine);
        _slot!.Modify(state, data =>
        {
            data.Maps[state.CurrentActIndex] = mainMap;
            data.Progress[state.CurrentActIndex] = mainProgress;
            data.ActivePortal = session;
        });
    }

    internal static (BlackFlowSpireMap MainMap, BlackFlowSpireExplorationProgress MainProgress, int SourceNodeId)? ExitPortal(RunState state)
    {
        var act = state.CurrentActIndex;
        var data = _slot!.Get(state);
        if (data.ActivePortal is not { } portal || portal.SourceActIndex != act) return null;
        var sourceNodeId = portal.SourceNodeId;
        var mainMap = data.Maps[act];
        var mainProgress = data.Progress[act];
        _slot.Modify(state, saved => saved.ActivePortal = null);
        return (mainMap, mainProgress, sourceNodeId);
    }

    public static BlackFlowSpireMap GetOrGenerate(RunState runState, BlackFlowSpireGenerationOptions? options = null)
    {
        var slot = _slot ?? throw new InvalidOperationException("BlackFlowSpire has not initialized its run-data slot.");
        if (slot.TryGet(runState, out var saved))
        {
            if (saved.SchemaVersion != BlackFlowSpireRunData.CurrentSchemaVersion)
                throw new InvalidDataException("Unsupported BlackFlowSpire run-data version.");
            if (saved.ActivePortal is { } portal && portal.SourceActIndex == runState.CurrentActIndex)
            {
                BlackFlowSpireMapValidator.Validate(portal.Map);
                if (BlackFlowSpireTeam.IsGuest) return portal.Map;
                var portalRevealed = BlackFlowSpireFog.RevealNearby(portal.Map, saved.Engine).Count > 0;
                portalRevealed |= BlackFlowSpireCollectibleRules.RevealMap(portal.Map, saved.Engine);
                if (portalRevealed)
                    slot.Modify(runState, data =>
                    {
                        if (data.ActivePortal != null) data.ActivePortal.Map = portal.Map;
                    });
                return portal.Map;
            }
            if (saved.Maps.TryGetValue(runState.CurrentActIndex, out var existing))
            {
                BlackFlowSpireMapValidator.Validate(existing);
                if (BlackFlowSpireTeam.IsGuest) return existing;
                var revealed = BlackFlowSpireFog.RevealNearby(existing, saved.Engine).Count > 0;
                revealed |= BlackFlowSpireCollectibleRules.RevealMap(existing, saved.Engine);
                if (revealed)
                    slot.Modify(runState, data => data.Maps[runState.CurrentActIndex] = existing);
                return existing;
            }
        }
        var reentries = slot.Get(runState).ReminiscenceReentries.GetValueOrDefault(runState.CurrentActIndex);
        var map = GenerateFloor(runState, options, reentries);
        slot.Modify(runState, data => data.Maps.Add(runState.CurrentActIndex, map));
        return map;
    }

    internal static void RegenerateForReminiscence(RunState state)
    {
        var act = state.CurrentActIndex;
        var reentries = checked(_slot!.Get(state).ReminiscenceReentries.GetValueOrDefault(act) + 1);
        var map = GenerateFloor(state, options: null, reentries);
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        // Native run history keeps earlier visits so only the new map's indexes start fresh.
        progress.HistoryStartIndex = state.MapPointHistory.ElementAtOrDefault(act)?.Count ?? 0;
        _slot.Modify(state, data =>
        {
            data.Engine.Collectibles.ReminiscenceUsed = true;
            data.ReminiscenceReentries[act] = reentries;
            data.Maps[act] = map;
            data.Progress[act] = progress;
        });
    }

    private static BlackFlowSpireMap GenerateFloor(RunState runState, BlackFlowSpireGenerationOptions? options, int reentries)
    {
        var seed = reentries > 0
            ? FormattableString.Invariant($"{runState.Rng.Seed}/reminiscence/{reentries}")
            : string.IsNullOrWhiteSpace(runState.Rng.StringSeed)
            ? runState.Rng.Seed.ToString(CultureInfo.InvariantCulture)
            : runState.Rng.StringSeed;
        var engine = GetEngine(runState);
        options ??= BlackFlowSpireFloorPlan.GenerationOptions(runState.CurrentActIndex);
        options = options with { IsMultiplayer = runState.Players.Count > 1 };
        options = BlackFlowSpireCollectibleRules.ModifyGenerationOptions(engine.Collectibles, options);
        var map = BlackFlowSpireMapGenerator.Generate(seed, runState.CurrentActIndex, options);
        BlackFlowSpireEncounterService.Populate(runState, map);
        BlackFlowSpireNaturalRules.NodesRevealed(engine, map.Nodes.Count(node => node.Revealed && node.Kind != BlackFlowSpireNodeKind.Empty));
        BlackFlowSpireCollectibleRules.RevealMap(map, engine);
        return map;
    }
}
