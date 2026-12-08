using System.Text.Json;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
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
            if (progress.PendingTopiaOriginium > 0)
                await BlackFlowSpireCollectibleService.SettleGold(state, map, replicated: BlackFlowSpireTeam.IsOnline);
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
                var collectibles = BlackFlowSpireCollectibleService.GetInventory(state);
                if (action != BlackFlowSpireTeamAction.EmployHire || (uint)index >= (uint)slots.Length
                    || !BlackFlowSpireEmployRules.CanHire(stock, slots[index], player.Gold, collectibles)) return false;
                var slot = slots[index];
                BlackFlowSpireGenerationService.AddEmployedCard(state, player.NetId, slot.Card);
                slots[index] = slot with { Hired = true };
                stock.RemainingHires--;
                price = BlackFlowSpireEmployRules.HirePrice(slot, collectibles);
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
            var pool = EmployCardPool(state, player).ToArray();
            var common = pool.Where(card => card.Rarity == CardRarity.Common).ToList();
            var paid = pool.Where(card => card.Rarity is CardRarity.Uncommon or CardRarity.Rare).ToList();
            candidates.Add(player.NetId, BlackFlowSpireEmployRules.Draw(map, player.NetId, refreshes, common, paid, canonical =>
                CaptureUpgradedEmployCard(canonical, player)));
        }
        return candidates;
    }

    internal static (ulong PlayerId, JsonElement Card)[] DrawChessboxRecruits(RunState state, int count)
    {
        var players = state.Players.OrderBy(player => player.NetId)
            .Select(player => (Player: player, Pool: EmployCardPool(state, player).Where(card => card.Rarity == CardRarity.Rare).ToList()))
            .Where(entry => entry.Pool.Count > 0).ToArray();
        if (players.Length == 0) return [];

        var seed = FormattableString.Invariant($"{state.Rng.Seed}");
        var random = new StableRandom(seed, state.CurrentActIndex, "collectible/rogue_6_relic_cargo_22");
        foreach (var (_, pool) in players) random.Shuffle(pool);

        var recruits = new (ulong, JsonElement)[count];
        for (var index = 0; index < count; index++)
        {
            var (player, pool) = players[index % players.Length];
            var card = pool[index / players.Length % pool.Count];
            recruits[index] = (player.NetId, CaptureUpgradedEmployCard(card, player));
        }
        return recruits;
    }

    private static IEnumerable<CardModel> EmployCardPool(RunState state, Player player) =>
        OriginalUpgradableCards(state, player.Character.CardPool.AllCards);

    private static IEnumerable<CardModel> OriginalUpgradableCards(RunState state, IEnumerable<CardModel> cards) =>
        cards.Where(card => card.GetType().Assembly == typeof(CardModel).Assembly && card.IsAllowedInRun(state) && card.IsUpgradable)
            .DistinctBy(card => card.Id).OrderBy(card => card.Id.Category, StringComparer.Ordinal)
            .ThenBy(card => card.Id.Entry, StringComparer.Ordinal);

    private static JsonElement CaptureUpgradedEmployCard(CardModel canonical, Player player)
    {
        var card = canonical.ToMutable();
        card.Owner = player;
        card.UpgradeInternal(silent: true);
        card.FinalizeUpgradeInternal();
        return BlackFlowSpireGenerationService.CaptureCard(card);
    }
}
