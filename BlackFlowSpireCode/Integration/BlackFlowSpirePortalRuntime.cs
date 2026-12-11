using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Integration;

public static partial class BlackFlowSpireRuntime
{
    public static Task ResolvePortal(int argument) =>
        SubmitTeamAction(BlackFlowSpireTeamAction.Portal, argument, () => ResolvePortalCore(argument));

    internal static async Task ResolvePortalCore(int argument)
    {
        if (IsTraveling || !CanContinueRun || CombatManager.Instance.IsInProgress
            || State is not { } state || NMapScreen.Instance is not { } screen) return;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        if (!BlackFlowSpirePortalRules.IsPending(map, progress)) return;

        var engine = BlackFlowSpireGenerationService.GetEngine(state);
        if (argument == BlackFlowSpirePortalRules.ActionTeleport)
        {
            await EnterPortalCore(state, map, progress, screen);
            return;
        }

        var changed = argument switch
        {
            BlackFlowSpirePortalRules.ActionNoPart => BlackFlowSpirePortalRules.TrySelectNoPart(map, progress, engine),
            BlackFlowSpirePortalRules.ActionDecline => BlackFlowSpirePortalRules.TryDecline(map, progress),
            BlackFlowSpirePortalRules.ActionLeave => BlackFlowSpirePortalRules.TryLeave(map, progress),
            >= 0 => BlackFlowSpirePortalRules.TryPayPart(map, progress, engine, argument),
            _ => false
        };
        if (!changed) return;

        BlackFlowSpireGenerationService.MarkChanged(state, map, progress);
        if (argument == BlackFlowSpirePortalRules.ActionLeave)
        {
            if (progress.PendingTopiaOriginium > 0)
                await BlackFlowSpireCollectibleService.SettleGold(state, map, replicated: BlackFlowSpireTeam.IsOnline);
            BlackFlowSpirePortalUi.Dismiss(screen);
            await SaveManager.Instance.SaveRun(null);
            await RefreshMapAfterTravel(state, map, progress, screen);
            return;
        }

        await SaveManager.Instance.SaveRun(null);
        BlackFlowSpireMapUi.Show(screen, state, false);
        ActiveScreenContext.Instance.Update();
    }

    private static async Task EnterPortalCore(RunState state, BlackFlowSpireMap mainMap,
        BlackFlowSpireExplorationProgress mainProgress, NMapScreen screen)
    {
        var session = BlackFlowSpirePortalRules.TryBeginTeleport(mainMap, mainProgress);
        if (session == null) return;

        try
        {
            IsTraveling = true;
            LastError = null;
            BlackFlowSpireGenerationService.EnterPortal(state, mainMap, mainProgress, session);
            if (mainProgress.PendingTopiaOriginium > 0)
                await BlackFlowSpireCollectibleService.SettleGold(state, mainMap, replicated: BlackFlowSpireTeam.IsOnline);
            state.Map = new BlackFlowSpireActMap(session.Map);
            var start = session.Map.GetNode(session.Map.PositionNodeId);
            Visited(state).Add(new MapCoord(start.X, start.Y));
            NMapScreen.Instance?.SetMap(state.Map, state.Rng.Seed, true);
            await BlackFlowSpireCollectibleService.OnFloorEntered(state, session.Map);
            await SaveManager.Instance.SaveRun(null);
            Entry.Logger.Info($"[BlackFlowSpire] Entered portal: zone={session.PortalZoneId}, utopia={session.UtopiaId}, nodes={session.Map.Nodes.Count}");
        }
        finally
        {
            IsTraveling = false;
        }

        BlackFlowSpirePortalUi.Dismiss(screen);
        BlackFlowSpireMapUi.Show(screen, state, false, focusCurrent: true);
        ActiveScreenContext.Instance.Update();
        BlackFlowSpireZoneEntryUi.TryShowPortal(session.Map, playTransitionSound: true);
    }

    public static Task ConfirmPortalStepZero() =>
        SubmitTeamAction(BlackFlowSpireTeamAction.PortalStepZero, 0, ConfirmPortalStepZeroCore);

    internal static async Task ConfirmPortalStepZeroCore()
    {
        if (IsTraveling || !CanContinueRun || CombatManager.Instance.IsInProgress
            || State is not { } state || NMapScreen.Instance is not { } screen) return;
        var currentMap = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var currentProgress = BlackFlowSpireGenerationService.GetProgress(state);
        if (!BlackFlowSpirePortalRules.IsStepZeroPending(currentMap, currentProgress)) return;

        var restored = BlackFlowSpireGenerationService.ExitPortal(state);
        if (restored is not { } target) return;

        try
        {
            IsTraveling = true;
            LastError = null;
            state.Map = new BlackFlowSpireActMap(target.MainMap);
            var source = target.MainMap.GetNode(target.SourceNodeId);
            target.MainMap.PositionNodeId = target.SourceNodeId;
            Visited(state).Add(new MapCoord(source.X, source.Y));
            NMapScreen.Instance?.SetMap(state.Map, state.Rng.Seed, true);
            BlackFlowSpireGenerationService.MarkChanged(state, target.MainMap, target.MainProgress);
            await SaveManager.Instance.SaveRun(null);
            Entry.Logger.Info($"[BlackFlowSpire] Exited portal back to act={state.CurrentActIndex}, node={target.SourceNodeId}, mainAP={target.MainProgress.ActionPointsRemaining}");
        }
        finally
        {
            IsTraveling = false;
        }

        BlackFlowSpirePortalUi.DismissStepZero(screen);
        await RefreshMapAfterTravel(state, target.MainMap, target.MainProgress, screen, focusCurrent: true);
        ActiveScreenContext.Instance.Update();
    }
}
