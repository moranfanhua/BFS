using System.Text.Json.Serialization;

namespace BlackFlowSpire.Parts;

// Only parts with an original purchase price belong here. Purchase price is
// independent of a natural part's appraisal or its eventual resale value.
public sealed record BlackFlowSpireShopPartDefinition(string Id, int PurchaseOriginium,
    BlackFlowSpireProcessedPartKind? Processed = null, BlackFlowSpireNaturalPartKind? Natural = null, BlackFlowSpireConceptPartKind? Concept = null)
{
    public void Grant(BlackFlowSpireEngineInventory inventory)
    {
        if (Processed is { } processed) BlackFlowSpirePartRegistry.Get(processed).GrantTo(inventory);
        else if (Natural is { } natural) BlackFlowSpirePartRegistry.Get(natural).GrantTo(inventory);
        else if (Concept is { } concept) BlackFlowSpirePartRegistry.Get(concept).GrantTo(inventory);
        else throw new InvalidOperationException("Shop part has no kind.");
    }
}

public static class BlackFlowSpireShopParts
{
    // Registry order preserves the purchase pool used by seeded trader rolls.
    public static IReadOnlyList<BlackFlowSpireShopPartDefinition> All { get; } =
        Array.AsReadOnly(BlackFlowSpirePartRegistry.All.Where(behavior => behavior.IsSoldAtTrader).Select(ToDefinition).ToArray());

    private static readonly IReadOnlyDictionary<string, BlackFlowSpireShopPartDefinition> ById = All.ToDictionary(part => part.Id);

    public static BlackFlowSpireShopPartDefinition Get(string id) => ById.TryGetValue(id, out var part)
        ? part : throw new ArgumentOutOfRangeException(nameof(id), id, "Part is not sold at traders.");

    public static string IconId(BlackFlowSpireProcessedPartKind kind) => BlackFlowSpirePartRegistry.Get(kind).IconId;
    public static string IconId(BlackFlowSpireNaturalPartKind kind) => BlackFlowSpirePartRegistry.Get(kind).IconId;
    public static string IconId(BlackFlowSpireConceptPartKind kind) => BlackFlowSpirePartRegistry.Get(kind).IconId;

    private static BlackFlowSpireShopPartDefinition ToDefinition(BlackFlowSpirePartBehavior behavior)
    {
        var price = behavior.PurchaseOriginium!.Value;
        return behavior switch
        {
            BlackFlowSpireProcessedPartBehavior part => new(part.IconId, price, Processed: part.Kind),
            BlackFlowSpireNaturalPartBehavior part => new(part.IconId, price, Natural: part.Kind),
            BlackFlowSpireConceptPartBehavior part => new(part.IconId, price, Concept: part.Kind),
            _ => throw new InvalidOperationException("Unknown shop part category.")
        };
    }
}

public sealed class BlackFlowSpireShopPartStock
{
    public string PartId { get; set; } = "";
    public bool Purchased { get; set; }
    public int RestockCount { get; set; }
    public int RefreshCount { get; set; }
    public int FreeRefreshCount { get; set; }

    [JsonIgnore] public int PaidRefreshCount => RefreshCount - FreeRefreshCount;

    public void RecordRefresh(bool paid)
    {
        RefreshCount++;
        if (!paid) FreeRefreshCount++;
    }

    internal void Refresh(bool paid, string partId)
    {
        RecordRefresh(paid);
        RestockCount = 0;
        PartId = partId;
        Purchased = false;
    }
}
