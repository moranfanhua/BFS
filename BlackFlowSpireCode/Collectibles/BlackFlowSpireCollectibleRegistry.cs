namespace BlackFlowSpire.Collectibles;

public static class BlackFlowSpireCollectibleRegistry
{
    private static readonly Dictionary<int, BlackFlowSpireCollectibleBehavior> ByNumber = Discover();

    public static IReadOnlyList<BlackFlowSpireCollectibleBehavior> All { get; } =
        Array.AsReadOnly(ByNumber.Values.OrderBy(behavior => behavior.Number).ToArray());

    public static BlackFlowSpireCollectibleBehavior? Find(int number) => ByNumber.GetValueOrDefault(number);

    public static IEnumerable<(BlackFlowSpireCollectible Item, BlackFlowSpireCollectibleBehavior Behavior)> GetOwned(
        BlackFlowSpireCollectibleInventory inventory)
    {
        if (inventory.OwnedIds.Count == 0) yield break;

        // FindOwned selects one catalog member per family, including when several grades are present.
        foreach (var behavior in All)
            if (inventory.FindOwned(behavior.Number) is { } item)
                yield return (item, behavior);
    }

    private static Dictionary<int, BlackFlowSpireCollectibleBehavior> Discover()
    {
        var baseType = typeof(BlackFlowSpireCollectibleBehavior);
        var behaviors = new Dictionary<int, BlackFlowSpireCollectibleBehavior>();
        foreach (var type in baseType.Assembly.GetTypes())
        {
            if (type.IsAbstract || !type.IsSubclassOf(baseType)) continue;
            var behavior = (BlackFlowSpireCollectibleBehavior)Activator.CreateInstance(type, nonPublic: true)!;
            if (!behaviors.TryAdd(behavior.Number, behavior))
                throw new InvalidOperationException($"Duplicate collectible number {behavior.Number}: "
                    + $"{behaviors[behavior.Number].GetType().Name} and {type.Name}.");
        }
        return behaviors;
    }
}
