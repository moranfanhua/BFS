using System.Text.Json;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Map.Exploration;

public sealed record BlackFlowSpireEmploySlot(JsonElement Card, int Price, bool Hired = false);

public sealed class BlackFlowSpireEmployStock
{
    public int RemainingHires { get; set; } = BlackFlowSpireEmployRules.HireLimit;
    public int Refreshes { get; set; }
    public Dictionary<ulong, BlackFlowSpireEmploySlot[]> Candidates { get; set; } = [];
}

internal static class BlackFlowSpireEmployRules
{
    public const int HireLimit = 3;
    public const int RefreshLimit = 4;
    public const int CandidateCount = 8;
    private const int FreeSlots = 3;
    private const int PaidPrice = 40;

    public static bool IsChoice(BlackFlowSpireMap map, BlackFlowSpireNode node) =>
        node.Content == BlackFlowSpireNodeContent.Employ && !node.Completed
        && BlackFlowSpireResidentRules.Occupant(map, node.Id) == null;

    public static bool IsPending(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) =>
        progress.PendingNodeId == map.PositionNodeId && IsChoice(map, map.GetNode(map.PositionNodeId));

    public static int? RefreshGold(BlackFlowSpireEmployStock stock) =>
        stock.Refreshes < RefreshLimit ? (stock.Refreshes + 1) * PaidPrice : null;

    public static int HirePrice(BlackFlowSpireEmploySlot slot, BlackFlowSpireCollectibleInventory? collectibles) =>
        collectibles == null ? slot.Price : BlackFlowSpireCollectibleRules.EmployHirePrice(collectibles, slot.Price);

    public static bool CanHire(BlackFlowSpireEmployStock stock, BlackFlowSpireEmploySlot slot, int gold,
        BlackFlowSpireCollectibleInventory? collectibles = null) =>
        stock.RemainingHires > 0 && !slot.Hired && gold >= HirePrice(slot, collectibles);

    public static bool TryLeave(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (!IsPending(map, progress)) return false;
        BlackFlowSpireNodeLifecycle.MakeEmpty(map.GetNode(map.PositionNodeId), createdByCompletion: true);
        progress.PendingNodeId = null;
        BlackFlowSpireTravelRules.NotifyNodeCompleted(map, progress, map.PositionNodeId);
        return true;
    }

    public static BlackFlowSpireEmploySlot[] Draw<T>(BlackFlowSpireMap map, ulong playerId, int refreshes,
        List<T> common, List<T> paid, Func<T, JsonElement> capture)
    {
        if (common.Count == 0 || paid.Count == 0) return [];
        var random = new StableRandom(map.Seed, map.ActIndex, FormattableString.Invariant($"employ-stock/v1/{map.PositionNodeId}/{playerId}/{refreshes}"));
        random.Shuffle(common);
        random.Shuffle(paid);
        return Enumerable.Range(0, CandidateCount).Select(index => index < FreeSlots
            ? new BlackFlowSpireEmploySlot(capture(common[index % common.Count]), 0)
            : new BlackFlowSpireEmploySlot(capture(paid[(index - FreeSlots) % paid.Count]), PaidPrice)).ToArray();
    }

    public static void Populate(BlackFlowSpireMap map)
    {
        var random = new StableRandom(map.Seed, map.ActIndex, "employ/v1");
        if (random.Next(100) >= map.Options.EmployChancePercent) return;
        var candidates = map.Nodes.Where(node => node.Content == BlackFlowSpireNodeContent.Event
            && node.Details == null).OrderBy(node => node.Id).ToArray();
        if (candidates.Length > 0)
            candidates[random.Next(candidates.Length)].Content = BlackFlowSpireNodeContent.Employ;
    }
}
