namespace BlackFlowSpire.Incidents;

public static class BlackFlowSpireIncidentRegistry
{
    private static readonly Dictionary<string, BlackFlowSpireIncidentBehavior> ById = new(StringComparer.Ordinal);

    public static IReadOnlyList<BlackFlowSpireIncidentBehavior> All { get; }

    static BlackFlowSpireIncidentRegistry()
    {
        var behaviors = Discover().OrderBy(behavior => behavior.Order).ToArray();
        var byOrder = new Dictionary<int, BlackFlowSpireIncidentBehavior>();
        foreach (var behavior in behaviors)
        {
            if (!ById.TryAdd(behavior.Id, behavior))
                throw new InvalidOperationException($"Duplicate incident ID '{behavior.Id}': "
                    + $"{ById[behavior.Id].GetType().Name} and {behavior.GetType().Name}.");
            if (!byOrder.TryAdd(behavior.Order, behavior))
                throw new InvalidOperationException($"Duplicate incident order {behavior.Order}: "
                    + $"{byOrder[behavior.Order].GetType().Name} and {behavior.GetType().Name}.");
        }
        All = Array.AsReadOnly(behaviors);
    }

    public static BlackFlowSpireIncidentBehavior? Find(string id) => ById.GetValueOrDefault(id);
    public static BlackFlowSpireIncidentBehavior Get(string id) => ById[id];

    private static IEnumerable<BlackFlowSpireIncidentBehavior> Discover()
    {
        var baseType = typeof(BlackFlowSpireIncidentBehavior);
        foreach (var type in baseType.Assembly.GetTypes())
        {
            if (type.IsAbstract || !type.IsSubclassOf(baseType)) continue;
            yield return (BlackFlowSpireIncidentBehavior)Activator.CreateInstance(type, nonPublic: true)!;
        }
    }
}
