using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration;

[HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterNextAct))]
internal static class BlackFlowSpireReminiscencePatch
{
    private static RunState? _reentering;
    private static readonly AccessTools.FieldRef<ActChangeSynchronizer, int> LastTransitioningAct =
        AccessTools.FieldRefAccess<ActChangeSynchronizer, int>("_lastTransitioningActIndex");

    internal static bool IsReentering(RunState state) => ReferenceEquals(state, _reentering);

    private static bool Prefix(RunManager __instance, ref Task __result)
    {
        if (__instance.DebugOnlyGetState() is not { } state || !BlackFlowSpireGenerationService.IsEnabled(state)) return true;
        if (IsReentering(state))
        {
            __result = Task.CompletedTask;
            return false;
        }
        if (BlackFlowSpireTeam.IsOnline && !BlackFlowSpireTeam.InCommand(state))
        {
            __result = BlackFlowSpireTeam.AdvanceFromNativeVote(state);
            return false;
        }
        var collectibles = BlackFlowSpireCollectibleService.GetInventory(state);
        if (!BlackFlowSpireCollectibleRules.ReentersFloor(collectibles)) return true;
        __result = Reenter(__instance, state);
        return false;
    }

    private static async Task Reenter(RunManager manager, RunState state)
    {
        var act = state.CurrentActIndex;
        _reentering = state;
        try
        {
            // SetActInternal clears visited coordinates, but the same-index setter skips these counters.
            state.ActFloor = 0;
            AccessTools.PropertySetter(typeof(RunState), nameof(RunState.NextRoomId)).Invoke(state, [0]);
            await manager.EnterAct(act);
            // The native Boss vote otherwise rejects all subsequent votes from this act.
            if (LastTransitioningAct(manager.ActChangeSynchronizer) == act)
                LastTransitioningAct(manager.ActChangeSynchronizer) = act - 1;
            await SaveManager.Instance.SaveRun(null);
        }
        finally { _reentering = null; }
    }
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterAct))]
internal static class BlackFlowSpireZoneEntryPatch
{
    private static void Prefix(RunManager __instance, int currentActIndex, out Action? __state)
    {
        __state = null;
        var state = __instance.DebugOnlyGetState();
        if (state == null || !BlackFlowSpireGenerationService.IsEnabled(state)) return;
        var advances = currentActIndex > state.CurrentActIndex || BlackFlowSpireReminiscencePatch.IsReentering(state);

        // Wait for the destination room before covering it, including on floor one.
        void Entered()
        {
            if (!ReferenceEquals(__instance.DebugOnlyGetState(), state) || state.CurrentActIndex != currentActIndex) return;
            __instance.ActEntered -= Entered;
            BlackFlowSpireZoneEntryUi.TryShow(currentActIndex, playTransitionSound: advances);
        }

        __state = Entered;
        __instance.ActEntered += Entered;
    }

    private static void Postfix(RunManager __instance, Action? __state, ref Task __result)
    {
        if (__state != null) __result = DetachAfterEntry(__instance, __state, __result);
    }

    private static async Task DetachAfterEntry(RunManager manager, Action handler, Task entry)
    {
        try { await entry; }
        finally { manager.ActEntered -= handler; }
    }
}

[HarmonyPatch(typeof(NGame), nameof(NGame.LoadRun))]
internal static class BlackFlowSpireZoneEntryLoadPatch
{
    private static void Prefix(RunState runState, out int __state) => __state = runState.CurrentActIndex;

    private static void Postfix(RunState runState, int __state, ref Task __result)
    {
        if (BlackFlowSpireGenerationService.IsEnabled(runState))
            __result = HarmonyAsyncTaskBridge.After(__result, () => ShowAfterLoad(runState, __state));
    }

    private static void ShowAfterLoad(RunState state, int savedActIndex)
    {
        // A checkpointed exit can advance during restore. Its EnterAct hook
        // owns the destination intro, so avoid replaying the departed floor.
        if (!BlackFlowSpireRuntime.IsTraveling && ReferenceEquals(BlackFlowSpireRuntime.State, state)
            && state.CurrentActIndex == savedActIndex)
        {
            if (BlackFlowSpireGenerationService.GetActivePortal(state) is { } portal)
                BlackFlowSpireZoneEntryUi.TryShowPortal(portal.Map);
            else
                BlackFlowSpireZoneEntryUi.TryShow(savedActIndex);
        }
    }
}
