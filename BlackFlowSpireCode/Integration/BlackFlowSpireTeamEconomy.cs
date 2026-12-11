using System.Runtime.CompilerServices;
using BlackFlowSpire.Persistence;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Integration;

// Native gold commands and reward synchronization still run once for their actual owner.
// Replicas of the wallet update the vanilla HUD without running reward or spending hooks again.
internal static class BlackFlowSpireTeamEconomy
{
    private static readonly ConditionalWeakTable<RunState, Dictionary<Player, Action>> GoldListeners = new();
    [ThreadStatic] private static bool _updating;

    internal static void Initialize(RunState state)
    {
        if (!BlackFlowSpireTeam.IsOnline || state.Players.Count == 0 || !BlackFlowSpireGenerationService.IsEnabled(state)) return;
        // The native event still fires when the JIT inlines the Gold setter.
        var listeners = GoldListeners.GetOrCreateValue(state);
        foreach (var player in state.Players)
        {
            if (listeners.ContainsKey(player)) continue;
            var previous = player.Gold;
            Action listener = () =>
            {
                var delta = player.Gold - previous;
                previous = player.Gold;
                OnGoldChanged(state, player, delta);
            };
            listeners.Add(player, listener);
            player.GoldChanged += listener;
        }

        var data = BlackFlowSpireGenerationService.TeamData(state);
        if (data.TeamGoldPooled) return;
        var balance = (int)Math.Min(int.MaxValue, state.Players.Sum(player => (long)player.Gold));
        data.TeamGoldPooled = true;
        SetBalance(state, balance);
        BlackFlowSpireGenerationService.SaveTeamChange(state);
    }

    internal static void Detach(RunState state)
    {
        if (!GoldListeners.TryGetValue(state, out var listeners)) return;
        foreach (var (player, listener) in listeners) player.GoldChanged -= listener;
        GoldListeners.Remove(state);
    }

    internal static Task SpendPersonalGold(Player player, int price)
    {
        if (BlackFlowSpireTeam.IsOnline && player.RunState is RunState state)
            BlackFlowSpireGenerationService.TeamData(state).TeamGoldHasPersonalSpending = true;
        var wasUpdating = _updating;
        _updating = true;
        // LoseGold updates the native balance and history synchronously.
        try { return PlayerCmd.LoseGold(price, player, GoldLossType.Spent); }
        finally { _updating = wasUpdating; }
    }

    private static void OnGoldChanged(RunState state, Player player, int delta)
    {
        if (_updating || !ReferenceEquals(player.RunState, state) || !BlackFlowSpireTeam.IsOnline
            || !BlackFlowSpireGenerationService.IsEnabled(state)
            || !state.Players.Contains(player)) return;
        var data = BlackFlowSpireGenerationService.TeamData(state);
        if (!data.TeamGoldPooled) return;
        if (!data.TeamGoldHasPersonalSpending)
        {
            SetBalance(state, player.Gold);
            return;
        }
        // Shared gains and expenses apply the same delta to each wallet, preserving
        // gold differences introduced by individual purchases.
        _updating = true;
        try
        {
            foreach (var teammate in state.Players)
                if (teammate != player) teammate.Gold = (int)Math.Clamp((long)teammate.Gold + delta, 0, int.MaxValue);
        }
        finally { _updating = false; }
    }

    private static void SetBalance(RunState state, int balance)
    {
        _updating = true;
        try
        {
            foreach (var player in state.Players)
                if (player.Gold != balance) player.Gold = balance;
        }
        finally { _updating = false; }
    }
}
