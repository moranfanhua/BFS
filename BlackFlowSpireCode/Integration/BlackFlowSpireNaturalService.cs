using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Topia;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Integration;

public static class BlackFlowSpireNaturalService
{
    // Seed cultivation and exchanges have their own event flows.
    public static Func<RunState, BlackFlowSpireNaturalPart, Task<bool>>? CageControllerEventHandler { get; set; }
    public static Func<RunState, Task<bool>>? TraderRefreshHandler { get; set; }

    public static async Task<BlackFlowSpireNaturalPart> Grant(BlackFlowSpireNaturalPartKind kind)
    {
        var state = RequireState();
        BlackFlowSpireNaturalPart? part = null;
        BlackFlowSpireGenerationService.ModifyEngine(state, engine => part = engine.AddNatural(kind));
        await BlackFlowSpirePartService.SaveAndRefresh(state);
        return part!;
    }

    public static async Task Discard(int id)
    {
        var state = RequireState();
        var part = BlackFlowSpireGenerationService.GetEngine(state).NaturalParts.FirstOrDefault(part => part.Id == id)
            ?? throw new ArgumentException("Unknown natural part.", nameof(id));
        var saleGold = BlackFlowSpireCollectibleRules.ReimbursesPartDiscard(BlackFlowSpireCollectibleService.GetInventory(state))
            ? SaleGold(part) : 0;
        BlackFlowSpireGenerationService.ModifyEngine(state, engine => engine.DiscardNatural(id));
        await BlackFlowSpireCollectibleService.PayDiscard(state, saleGold);
        await BlackFlowSpirePartService.SaveAndRefresh(state);
    }

    public static int SaleGold(BlackFlowSpireNaturalPart part, BlackFlowSpireMap? map = null) =>
        BlackFlowSpireTopiaRules.PartSaleGold(map, checked(part.Appraisal * BlackFlowSpirePartService.GoldPerOriginium));

    public static async Task Sell(int id)
    {
        var state = RequireState();
        if (state.CurrentRoom is not MerchantRoom) throw new InvalidOperationException("Natural parts can only be sold at a trader.");
        var part = BlackFlowSpireGenerationService.GetEngine(state).NaturalParts.FirstOrDefault(part => part.Id == id)
            ?? throw new ArgumentException("Unknown natural part.", nameof(id));
        var gold = SaleGold(part, BlackFlowSpireGenerationService.GetActiveMap(state));
        BlackFlowSpireGenerationService.ModifyEngine(state, engine => engine.DiscardNatural(id));
        BlackFlowSpireConceptService.NaturalSold(state, part.Appraisal);
        if (gold > 0)
        {
            await PlayerCmd.GainGold(gold, LocalContext.GetMe(state) ?? throw new InvalidOperationException("No local player."));
            if (BlackFlowSpireTeam.InCommand(state)) BlackFlowSpireTeam.RecordGold(state, gold);
            else RunManager.Instance.RewardSynchronizer.SyncLocalObtainedGold(gold);
        }
        await FinishSale(state, part);
        await BlackFlowSpirePartService.SaveAndRefresh(state);
    }

    internal static async Task FinishSale(RunState state, BlackFlowSpireNaturalPart part)
    {
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        if (BlackFlowSpirePartRegistry.Get(part.Kind).RefreshesTraderOnSale
            && map.GetNode(map.PositionNodeId).Details?.VisualId != Map.Presentation.BlackFlowSpireNodeVisuals.SCRAP_SHOP
            && TraderRefreshHandler is { } refresh)
            await refresh(state);
        await BlackFlowSpireConceptService.SettleRewards(state);
    }

    internal static async Task PayMovementCosts(RunState state, IReadOnlyList<int>? ids, bool replicated)
    {
        if (ids == null || ids.Count == 0) return;
        var player = BlackFlowSpireTeam.Owner(state) ?? throw new InvalidOperationException("No player owns the part cost.");
        var engine = BlackFlowSpireGenerationService.GetEngine(state);
        foreach (var id in ids.Order())
        {
            var part = engine.NaturalParts.FirstOrDefault(part => part.Id == id);
            if (part == null) continue;
            var behavior = BlackFlowSpirePartRegistry.Get(part.Kind);
            var price = behavior.MovementPaymentOriginium * BlackFlowSpirePartService.GoldPerOriginium;
            if (price <= 0 || player.Gold < price) continue;
            await PlayerCmd.LoseGold(price, player, GoldLossType.Spent);
            BlackFlowSpireTeam.RecordGold(state, -price);
            if (!replicated) RunManager.Instance.RewardSynchronizer.SyncLocalGoldLost(price);
            BlackFlowSpireGenerationService.ModifyEngine(state, _ => part.Adjust(behavior.MovementPaymentAppraisalGain));
        }
    }

    private static RunState RequireState()
    {
        if (!BlackFlowSpireRuntime.CanContinueRun || BlackFlowSpireRuntime.IsTraveling || !BlackFlowSpireTeam.CanManage(BlackFlowSpireRuntime.State!)
            || (BlackFlowSpireTeam.IsOnline && MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsInProgress))
            throw new InvalidOperationException("No idle forest run is active.");
        return BlackFlowSpireRuntime.State!;
    }
}
