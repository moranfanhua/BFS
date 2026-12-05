using System.Text.Json;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Integration;

public static partial class BlackFlowSpireRuntime
{
    internal static Task<bool> ResolveIncident(RunState state, int choice)
    {
        if (!CanContinueRun || !ReferenceEquals(State, state) || !BlackFlowSpireTeam.CanTravel(state))
            return Task.FromResult(false);
        return BlackFlowSpireTeam.IsOnline
            ? BlackFlowSpireTeam.Operate(state, BlackFlowSpireTeamAction.Incident, choice) : ResolveIncidentCore(choice);
    }

    internal static bool CanChooseIncident(RunState state, BlackFlowSpireMap map, IncidentChoice choice, BlackFlowSpireNode? stronghold)
    {
        var data = BlackFlowSpireGenerationService.TeamData(state);
        return BlackFlowSpireIncidentRules.CanChoose(map, choice, BlackFlowSpireTeam.Owner(state)?.Gold ?? 0,
            data.TargetLife, data.Engine, stronghold)
            && (choice.Reward.Recruit == IncidentRecruit.None
                || state.Players.All(player => IncidentRecruitPool(state, player, choice.Reward.Recruit).Any()));
    }

    internal static async Task<bool> ResolveIncidentCore(int argument)
    {
        if (IsTraveling || !CanContinueRun || BlackFlowSpireTeam.IsGuest || CombatManager.Instance.IsInProgress
            || State is not { CurrentRoom: MapRoom } state || NMapScreen.Instance is not { IsOpen: true } screen
            || BlackFlowSpireMapUi.IsInspection(screen)) return false;

        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        if (!BlackFlowSpireIncidentRules.IsPending(map, progress) || progress.IncidentProgress is not { } incident) return false;
        var stronghold = BlackFlowSpireIncidentRules.FindStronghold(map, incident);
        var options = BlackFlowSpireIncidentRules.Options(incident, stronghold);
        var choice = options.FirstOrDefault(option => option.Id == argument);
        if (choice == null ? argument != BlackFlowSpireIncidentRules.Leave || options.Length > 0
            : !CanChooseIncident(state, map, choice, stronghold)) return false;

        var manager = RunManager.Instance;
        var visit = choice?.Destination == IncidentDestination.EnterStronghold;
        var enteringRoom = false;
        try
        {
            IsTraveling = true;
            LastError = null;
            BlackFlowSpireMoveResult? travel = null;
            if (choice == null)
                BlackFlowSpireIncidentRules.Complete(map, progress);
            else
            {
                var random = new StableRandom(map.Seed, map.ActIndex,
                    $"incident-choice/v1/{map.PositionNodeId}/{progress.StepsTaken}/{incident.EventId}/{incident.Stage}/{choice.Id}");
                var recruits = DrawIncidentRecruits(state, choice.Reward.Recruit, random);
                if (visit) await manager.FadeOut();
                if (choice.GoldCost > 0)
                {
                    var owner = BlackFlowSpireTeam.Owner(state) ?? throw new InvalidOperationException("No player owns the incident payment.");
                    await PlayerCmd.LoseGold(choice.GoldCost, owner, GoldLossType.Spent);
                    BlackFlowSpireTeam.RecordGold(state, -choice.GoldCost, owner);
                }
                travel = BlackFlowSpireGenerationService.ApplyIncidentChoice(state, map, progress, incident, choice, stronghold, random, recruits);
            }

            ((BlackFlowSpireActMap)state.Map).RefreshPointTypes();
            BlackFlowSpireGenerationService.MarkChanged(state, map, progress);
            if (travel is { } arrival)
            {
                enteringRoom = true;
                await EnterIncidentStronghold(state, map, progress, arrival);
            }
            else
            {
                try { await BlackFlowSpireCollectibleService.SettleGold(state, map, replicated: BlackFlowSpireTeam.IsOnline); }
                finally { await SaveManager.Instance.SaveRun(null); }
            }
            return true;
        }
        catch (Exception error)
        {
            LastError = error.Message;
            Entry.Logger.Error($"[BlackFlowSpire] Incident choice failed: {error}");
            if (enteringRoom && BlackFlowSpireTeam.InCommand(state)) throw;
            return false;
        }
        finally
        {
            IsTraveling = false;
            if (!BlackFlowSpireIncidentRules.IsPending(map, progress))
            {
                BlackFlowSpireIncidentUi.Dismiss(screen);
                await RefreshMapAfterTravel(state, map, progress, screen, focusCurrent: true);
                ActiveScreenContext.Instance.Update();
            }
            if (visit && CanContinueRun && ReferenceEquals(State, state)) await manager.FadeIn();
        }
    }

    private static async Task EnterIncidentStronghold(RunState state, BlackFlowSpireMap map,
        BlackFlowSpireExplorationProgress progress, BlackFlowSpireMoveResult arrival)
    {
        BlackFlowSpirePartService.PrepareMovementRewards(state, map, progress, arrival);
        BlackFlowSpireGenerationService.MarkChanged(state, map, progress);
        var node = map.GetNode(arrival.NodeId);
        BlackFlowSpireTeam.Emit(state, ForestBoundary.EnterNode);
        Visited(state).Add(new MapCoord(node.X, node.Y));
        AccessTools.PropertySetter(typeof(RunState), nameof(RunState.NextRoomId)).Invoke(state, [0]);
        await RunManager.Instance.EnterMapPointInternal(progress.StepsTaken, MapPointType.Monster, null, true);
        var history = state.MapPointHistory.ElementAtOrDefault(state.CurrentActIndex);
        if (history != null) progress.HistoryIndexes[node.Id] = history.Count - 1;
        BlackFlowSpireGenerationService.MarkChanged(state, map, progress);
        await BlackFlowSpirePartService.SettleMovementRewards(state, map, progress);
    }

    private static (ulong PlayerId, JsonElement Card)[] DrawIncidentRecruits(RunState state, IncidentRecruit recruit, StableRandom random)
    {
        if (recruit == IncidentRecruit.None) return [];
        return state.Players.OrderBy(player => player.NetId).Select(player =>
        {
            var pool = IncidentRecruitPool(state, player, recruit).ToArray();
            return (player.NetId, CaptureUpgradedEmployCard(pool[random.Next(pool.Length)], player));
        }).ToArray();
    }

    private static IEnumerable<CardModel> IncidentRecruitPool(RunState state, Player player, IncidentRecruit recruit) =>
        recruit == IncidentRecruit.Rare
            ? EmployCardPool(state, player).Where(card => card.Rarity == CardRarity.Rare)
            : OriginalUpgradableCards(state, ModelDb.AllCards).Where(card => card.Rarity is CardRarity.Common or CardRarity.Uncommon);
}
