using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Persistence;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Integration;

public static partial class BlackFlowSpireRuntime
{
    internal static bool PrepareEmployStock(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (BlackFlowSpireTeam.IsGuest || !BlackFlowSpireEmployRules.IsPending(map, progress)
            || progress.EmployStock.ContainsKey(map.PositionNodeId)) return false;
        progress.EmployStock.Add(map.PositionNodeId, new() { Candidates = DrawEmployCandidates(state, map, 0) });
        return true;
    }

    internal static Task<bool> SubmitEmploy(BlackFlowSpireTeamAction action, int index, int refreshes)
    {
        if (!CanContinueRun || IsTraveling || CombatManager.Instance.IsInProgress || State is not { CurrentRoom: MapRoom } state
            || LocalContext.GetMe(state) is not { } player) return Task.FromResult(false);
        return BlackFlowSpireTeam.IsOnline
            ? BlackFlowSpireTeam.Operate(state, action, index, ticket: refreshes)
            : ResolveEmploy(state, player, action, index, refreshes);
    }

    internal static async Task<bool> ResolveEmploy(RunState state, Player player, BlackFlowSpireTeamAction action,
        int index, long refreshes)
    {
        if (IsTraveling || state.CurrentRoom is not MapRoom || NMapScreen.Instance is not { IsOpen: true } screen) return false;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        if (action == BlackFlowSpireTeamAction.EmployLeave)
        {
            if (!BlackFlowSpireEmployRules.TryLeave(map, progress)) return false;
            ((BlackFlowSpireActMap)state.Map).RefreshPointTypes();
            BlackFlowSpireGenerationService.MarkChanged(state, map, progress);
            await RefreshMapAfterTravel(state, map, progress, screen, focusCurrent: true);
            ActiveScreenContext.Instance.Update();
        }
        else
        {
            if (!BlackFlowSpireEmployRules.IsPending(map, progress)
                || !progress.EmployStock.TryGetValue(map.PositionNodeId, out var stock) || stock.Refreshes != refreshes
                || !stock.Candidates.TryGetValue(player.NetId, out var slots) || slots.Length == 0) return false;
            int price;
            if (action == BlackFlowSpireTeamAction.EmployRefresh)
            {
                if (BlackFlowSpireEmployRules.RefreshGold(stock) is not int cost || player.Gold < cost) return false;
                // Prepare all player lineups before applying the player's payment.
                stock.Candidates = DrawEmployCandidates(state, map, stock.Refreshes + 1);
                stock.Refreshes++;
                price = cost;
            }
            else
            {
                if (action != BlackFlowSpireTeamAction.EmployHire || (uint)index >= (uint)slots.Length
                    || !BlackFlowSpireEmployRules.CanHire(stock, slots[index], player.Gold)) return false;
                var slot = slots[index];
                BlackFlowSpireGenerationService.AddEmployedCard(state, player.NetId, slot.Card);
                slots[index] = slot with { Hired = true };
                stock.RemainingHires--;
                price = slot.Price;
            }
            if (price > 0)
            {
                await BlackFlowSpireTeamEconomy.SpendPersonalGold(player, price);
                BlackFlowSpireTeam.RecordGold(state, -price, player, personal: true);
            }
            BlackFlowSpireGenerationService.MarkChanged(state, map, progress);
        }
        await SaveManager.Instance.SaveRun(null);
        return true;
    }

    private static Dictionary<ulong, BlackFlowSpireEmploySlot[]> DrawEmployCandidates(RunState state, BlackFlowSpireMap map, int refreshes)
    {
        var candidates = new Dictionary<ulong, BlackFlowSpireEmploySlot[]>();
        foreach (var player in state.Players)
        {
            var pool = player.Character.CardPool.AllCards
                .Where(card => card.GetType().Assembly == typeof(CardModel).Assembly && card.IsAllowedInRun(state) && card.IsUpgradable)
                .DistinctBy(card => card.Id).OrderBy(card => card.Id.Category, StringComparer.Ordinal)
                .ThenBy(card => card.Id.Entry, StringComparer.Ordinal).ToList();
            var common = pool.Where(card => card.Rarity == CardRarity.Common).ToList();
            var paid = pool.Where(card => card.Rarity is CardRarity.Uncommon or CardRarity.Rare).ToList();
            candidates.Add(player.NetId, BlackFlowSpireEmployRules.Draw(map, player.NetId, refreshes, common, paid, canonical =>
            {
                var card = canonical.ToMutable();
                card.Owner = player;
                card.UpgradeInternal(silent: true);
                card.FinalizeUpgradeInternal();
                return BlackFlowSpireGenerationService.CaptureCard(card);
            }));
        }
        return candidates;
    }
}
