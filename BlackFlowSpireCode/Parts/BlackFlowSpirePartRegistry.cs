namespace BlackFlowSpire.Parts;

public static class BlackFlowSpirePartRegistry
{
    private static readonly Dictionary<BlackFlowSpireProcessedPartKind, BlackFlowSpireProcessedPartBehavior> ProcessedByKind;
    private static readonly Dictionary<BlackFlowSpireNaturalPartKind, BlackFlowSpireNaturalPartBehavior> NaturalByKind;
    private static readonly Dictionary<BlackFlowSpireConceptPartKind, BlackFlowSpireConceptPartBehavior> ConceptByKind;
    private static readonly Dictionary<string, BlackFlowSpirePartBehavior> ById = new(StringComparer.Ordinal);

    public static IReadOnlyList<BlackFlowSpireProcessedPartBehavior> AllProcessed { get; }
    public static IReadOnlyList<BlackFlowSpireNaturalPartBehavior> AllNatural { get; }
    public static IReadOnlyList<BlackFlowSpireConceptPartBehavior> AllConcept { get; }
    public static IReadOnlyList<BlackFlowSpirePartBehavior> All { get; }

    static BlackFlowSpirePartRegistry()
    {
        var behaviors = Discover().ToArray();
        ProcessedByKind = IndexByKind(behaviors.OfType<BlackFlowSpireProcessedPartBehavior>(), behavior => behavior.Kind);
        NaturalByKind = IndexByKind(behaviors.OfType<BlackFlowSpireNaturalPartBehavior>(), behavior => behavior.Kind);
        ConceptByKind = IndexByKind(behaviors.OfType<BlackFlowSpireConceptPartBehavior>(), behavior => behavior.Kind);

        AllProcessed = Array.AsReadOnly(ProcessedByKind.Values.OrderBy(behavior => behavior.Kind).ToArray());
        AllNatural = Array.AsReadOnly(NaturalByKind.Values.OrderBy(behavior => behavior.Kind).ToArray());
        AllConcept = Array.AsReadOnly(ConceptByKind.Values.OrderBy(behavior => behavior.Kind).ToArray());
        All = Array.AsReadOnly<BlackFlowSpirePartBehavior>([.. AllProcessed, .. AllNatural, .. AllConcept]);

        foreach (var behavior in All)
            if (!ById.TryAdd(behavior.IconId, behavior))
                throw new InvalidOperationException($"Duplicate part icon ID '{behavior.IconId}': "
                    + $"{ById[behavior.IconId].GetType().Name} and {behavior.GetType().Name}.");
    }

    public static BlackFlowSpireProcessedPartBehavior Get(BlackFlowSpireProcessedPartKind kind) => Get(ProcessedByKind, kind);
    public static BlackFlowSpireNaturalPartBehavior Get(BlackFlowSpireNaturalPartKind kind) => Get(NaturalByKind, kind);
    public static BlackFlowSpireConceptPartBehavior Get(BlackFlowSpireConceptPartKind kind) => Get(ConceptByKind, kind);

    public static BlackFlowSpirePartBehavior GetById(string id) => ById.TryGetValue(id, out var behavior)
        ? behavior : throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown part icon ID.");

    private static TBehavior Get<TKind, TBehavior>(Dictionary<TKind, TBehavior> behaviors, TKind kind)
        where TKind : struct, Enum =>
        behaviors.TryGetValue(kind, out var behavior) ? behavior : throw new ArgumentOutOfRangeException(nameof(kind));

    private static IEnumerable<BlackFlowSpirePartBehavior> Discover()
    {
        foreach (var type in typeof(BlackFlowSpirePartBehavior).Assembly.GetTypes())
        {
            if (type.IsAbstract || !(type.IsSubclassOf(typeof(BlackFlowSpireProcessedPartBehavior))
                || type.IsSubclassOf(typeof(BlackFlowSpireNaturalPartBehavior))
                || type.IsSubclassOf(typeof(BlackFlowSpireConceptPartBehavior)))) continue;
            yield return (BlackFlowSpirePartBehavior)Activator.CreateInstance(type, nonPublic: true)!;
        }
    }

    private static Dictionary<TKind, TBehavior> IndexByKind<TKind, TBehavior>(
        IEnumerable<TBehavior> behaviors, Func<TBehavior, TKind> getKind)
        where TKind : struct, Enum
        where TBehavior : BlackFlowSpirePartBehavior
    {
        var byKind = new Dictionary<TKind, TBehavior>();
        foreach (var behavior in behaviors)
        {
            var kind = getKind(behavior);
            if (!Enum.IsDefined(kind))
                throw new InvalidOperationException($"{behavior.GetType().Name} has an unknown {typeof(TKind).Name}: {kind}.");
            if (!byKind.TryAdd(kind, behavior))
                throw new InvalidOperationException($"Duplicate {typeof(TKind).Name} {kind}: "
                    + $"{byKind[kind].GetType().Name} and {behavior.GetType().Name}.");
        }
        foreach (var kind in Enum.GetValues<TKind>())
            if (!byKind.ContainsKey(kind))
                throw new InvalidOperationException($"Missing behavior for {typeof(TKind).Name}.{kind}.");
        return byKind;
    }
}
