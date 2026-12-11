using System.Runtime.CompilerServices;
using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Parts;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Runs;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Shop;

// Prepared once per native inventory, after its original hidden slots initialize.
// Reopening a picker or refreshing the UI never draws another pair of offers.
internal sealed class BlackFlowSpireShopInventory
{
    public const int RefreshPriceStepOriginium = 4;
    private static readonly ConditionalWeakTable<MerchantInventory, BlackFlowSpireShopInventory> Inventories = new();
    private readonly MerchantInventory _inventory;
    private readonly List<MerchantEntry> _subscribed = [];

    public IReadOnlyList<BlackFlowSpireShopOfferEntry> Offers { get; private set; } = [];
    public BlackFlowSpireShopPartEntry? Part { get; private set; }
    public IReadOnlyList<BlackFlowSpireShopPartEntry> SecretParts { get; private set; } = [];
    public IReadOnlyList<BlackFlowSpireShopCollectibleEntry> Collectibles { get; private set; } = [];
    public bool IsSecret => SecretParts.Count > 0;
    public bool CanRefresh => Part != null || IsSecret;
    public int RefreshGold => checked(RefreshPriceStepOriginium
        * (1 + (Part?.PaidRefreshCount ?? SecretParts.FirstOrDefault()?.PaidRefreshCount ?? 0))
        * BlackFlowSpirePartService.GoldPerOriginium);

    public static BlackFlowSpireShopInventory Prepare(MerchantInventory inventory) =>
        Inventories.GetValue(inventory, static value => new BlackFlowSpireShopInventory(value));

    private BlackFlowSpireShopInventory(MerchantInventory inventory)
    {
        _inventory = inventory;
        ((IList<MerchantCardEntry>)inventory.CharacterCardEntries).Clear();
        ((IList<MerchantCardEntry>)inventory.ColorlessCardEntries).Clear();
        ((IList<MerchantPotionEntry>)inventory.PotionEntries).Clear();
        AccessTools.PropertySetter(typeof(MerchantInventory), nameof(MerchantInventory.CardRemovalEntry))
            .Invoke(inventory, [null]);

        SecretParts = BlackFlowSpireShopPartEntry.CreateSecret(inventory);
        if (!IsSecret)
        {
            Part = BlackFlowSpireShopPartEntry.Create(inventory);
            ReadTraderStock();
        }
        Subscribe();
    }

    private void ReadTraderStock(bool refresh = false)
    {
        var state = (RunState)_inventory.Player.RunState;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        var nodeId = map.PositionNodeId;
        if (refresh || !progress.ShopOffers.TryGetValue(nodeId, out var offers))
        {
            var kinds = Enum.GetValues<BlackFlowSpireShopOfferKind>().ToList();
            new StableRandom(map.Seed, map.ActIndex, $"trader-offers/{nodeId}/{Part?.RefreshCount ?? 0}").Shuffle(kinds);
            offers = kinds.Take(2).Select(kind => new BlackFlowSpireShopOfferStock { Kind = kind }).ToList();
            progress.ShopOffers[nodeId] = offers;
            BlackFlowSpireGenerationService.MarkChanged(state, map, progress);
        }
        if (refresh || !progress.ShopCollectibles.TryGetValue(nodeId, out var collectibles))
        {
            var engine = BlackFlowSpireGenerationService.GetEngine(state);
            collectibles = BlackFlowSpireTraderStock.RollCollectibles(map.Seed, map.ActIndex, nodeId, Part?.RefreshCount ?? 0, engine);
            progress.ShopCollectibles[nodeId] = collectibles;
            BlackFlowSpireGenerationService.MarkChanged(state, map, progress);
        }
        // Keep the saved stock and use the same order as the goods grid.
        var partSlots = Part == null ? 0 : 1;
        var slots = BlackFlowSpireTopiaRules.ShopSlotCount(map, nodeId, partSlots + offers.Count + collectibles.Count) - partSlots;
        Offers = offers.Take(slots).Select(stock => new BlackFlowSpireShopOfferEntry(_inventory.Player, stock)).ToArray();
        Collectibles = collectibles.Take(slots - Offers.Count)
            .Select(stock => new BlackFlowSpireShopCollectibleEntry(_inventory.Player, state, stock)).ToArray();
    }

    private void Subscribe()
    {
        _subscribed.AddRange(Collectibles);
        _subscribed.AddRange(Offers);
        if (Part != null) _subscribed.Add(Part);
        _subscribed.AddRange(SecretParts);
        foreach (var entry in _subscribed) entry.PurchaseCompleted += RefreshEntries;
    }

    public void RefreshStock(bool paid)
    {
        if (!CanRefresh) throw new InvalidOperationException("This trader does not support refreshing stock.");
        foreach (var entry in _subscribed) entry.PurchaseCompleted -= RefreshEntries;
        _subscribed.Clear();
        if (IsSecret)
        {
            var state = (RunState)_inventory.Player.RunState;
            var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
            var stock = BlackFlowSpireSecretShop.GetStock(state);
            var ids = BlackFlowSpireSecretShop.DrawStock(map, map.PositionNodeId, ++stock.RefreshCount);
            for (var index = 0; index < stock.Goods.Count; index++) stock.Goods[index].Refresh(paid, ids[index]);
            SecretParts = BlackFlowSpireShopPartEntry.CreateSecret(_inventory);
            BlackFlowSpireGenerationService.MarkChanged(state, map, BlackFlowSpireGenerationService.GetProgress(state));
        }
        else
        {
            Part!.RefreshStock(paid);
            ReadTraderStock(refresh: true);
        }
        Subscribe();
    }

    internal void ReadSharedStock()
    {
        foreach (var entry in _subscribed) entry.PurchaseCompleted -= RefreshEntries;
        _subscribed.Clear();
        if (IsSecret) SecretParts = BlackFlowSpireShopPartEntry.CreateSecret(_inventory);
        else
        {
            Part = BlackFlowSpireShopPartEntry.Create(_inventory);
            ReadTraderStock();
        }
        Subscribe();
    }

    private void RefreshEntries(PurchaseStatus _, MerchantEntry __)
    {
        foreach (var entry in _inventory.AllEntries) entry.OnMerchantInventoryUpdated();
        foreach (var collectible in Collectibles) collectible.OnMerchantInventoryUpdated();
        foreach (var offer in Offers) offer.OnMerchantInventoryUpdated();
        Part?.OnMerchantInventoryUpdated();
        foreach (var part in SecretParts) part.OnMerchantInventoryUpdated();
    }
}
