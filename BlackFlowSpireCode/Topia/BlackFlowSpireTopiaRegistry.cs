using System.Collections.Concurrent;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Topia;

public static class BlackFlowSpireTopiaRegistry
{
    private static readonly Dictionary<string, BlackFlowSpirePractopiaBehavior> PractopiaByType;
    private static readonly Dictionary<string, BlackFlowSpireSubPractopiaBehavior> SubPractopiaById;
    private static readonly Dictionary<string, BlackFlowSpireUtopiaBehavior> UtopiaById;
    private static readonly Dictionary<string, BlackFlowSpireTopiaBehavior> BuiltInEffects;
    private static readonly ConcurrentDictionary<string, IBlackFlowSpireTopiaEffect> Overrides = new(StringComparer.Ordinal);

    public static IReadOnlyList<BlackFlowSpirePractopiaBehavior> AllPractopiaBehaviors { get; }
    public static IReadOnlyList<BlackFlowSpireSubPractopiaBehavior> AllSubPractopiaBehaviors { get; }
    public static IReadOnlyList<BlackFlowSpireUtopiaBehavior> AllUtopiaBehaviors { get; }

    static BlackFlowSpireTopiaRegistry()
    {
        var behaviors = Discover().OrderBy(behavior => behavior.Order)
            .ThenBy(behavior => behavior.EffectId, StringComparer.Ordinal).ToArray();
        AllPractopiaBehaviors = Array.AsReadOnly(behaviors.OfType<BlackFlowSpirePractopiaBehavior>().ToArray());
        AllSubPractopiaBehaviors = Array.AsReadOnly(behaviors.OfType<BlackFlowSpireSubPractopiaBehavior>().ToArray());
        AllUtopiaBehaviors = Array.AsReadOnly(behaviors.OfType<BlackFlowSpireUtopiaBehavior>().ToArray());

        PractopiaByType = Index(AllPractopiaBehaviors, behavior => behavior.Type, "Practopia type");
        SubPractopiaById = Index(AllSubPractopiaBehaviors, behavior => behavior.Id, "Sub-Practopia ID");
        UtopiaById = Index(AllUtopiaBehaviors, behavior => behavior.Id, "Utopia ID");
        BuiltInEffects = Index(behaviors, behavior => behavior.EffectId, "Topia effect ID");
    }

    public static BlackFlowSpirePractopiaBehavior? FindPractopiaBehavior(string type) => PractopiaByType.GetValueOrDefault(type);
    public static BlackFlowSpireSubPractopiaBehavior? FindSubPractopiaBehavior(string id) => SubPractopiaById.GetValueOrDefault(id);
    public static BlackFlowSpireUtopiaBehavior? FindUtopiaBehavior(string id) => UtopiaById.GetValueOrDefault(id);

    public static bool Register(IBlackFlowSpireTopiaEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        var id = effect.EffectId;
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return Overrides.TryAdd(id, effect);
    }

    public static bool Unregister(string effectId) => Overrides.TryRemove(effectId, out _);

    public static IBlackFlowSpireTopiaEffect? FindEffect(string? effectId) =>
        effectId == null ? null : FindOverride(effectId) ?? BuiltInEffects.GetValueOrDefault(effectId);

    private static IBlackFlowSpireTopiaEffect? FindOverride(string effectId) => Overrides.GetValueOrDefault(effectId);

    public static IReadOnlyList<IBlackFlowSpireTopiaEffect> GetActiveEffects(BlackFlowSpireMap map, int? nodeId = null)
    {
        var active = new List<IBlackFlowSpireTopiaEffect>();
        if (map.Topia is { Cleared: false } topia && BlackFlowSpireTopiaCatalog.FindPractopia(topia.PractopiaId) is { } practopia
            && (!nodeId.HasValue || topia.AffectedNodeIds.Contains(nodeId.Value)))
        {
            var effect = FindOverride(practopia.Id) ?? FindOverride(practopia.Type) ?? FindPractopiaBehavior(practopia.Type);
            if (effect != null) active.Add(effect);
            if (BlackFlowSpireTopiaCatalog.FindSubPractopia(topia.SubPractopiaId) is { } subPractopia
                && (FindOverride(subPractopia.Id) ?? FindSubPractopiaBehavior(subPractopia.Id)) is { } subEffect)
                active.Add(subEffect);
        }
        foreach (var id in map.Utopias.Distinct(StringComparer.Ordinal))
            if (BlackFlowSpireTopiaCatalog.FindUtopia(id) is { } utopia
                && (FindOverride(utopia.Id) ?? FindUtopiaBehavior(utopia.Id)) is { } utopiaEffect)
                active.Add(utopiaEffect);
        return active;
    }

    internal static void DispatchFloorEntered(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        foreach (var effect in GetActiveEffects(map)) effect.OnFloorEntered(map, progress);
    }

    internal static void DispatchAffectedNodePassed(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress, int nodeId)
    {
        foreach (var effect in GetActiveEffects(map, nodeId)) effect.OnAffectedNodePassed(map, progress, nodeId);
    }

    internal static void DispatchNodeCompleted(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, int nodeId)
    {
        foreach (var effect in GetActiveEffects(map, nodeId)) effect.OnNodeCompleted(map, progress, nodeId);
    }

    internal static void DispatchTopiaCleared(IReadOnlyList<IBlackFlowSpireTopiaEffect> effects, BlackFlowSpireMap map,
        BlackFlowSpireExplorationProgress? progress, BlackFlowSpireTopiaClearNotice notice)
    {
        foreach (var effect in effects) effect.OnTopiaCleared(map, progress, notice);
    }

    private static IEnumerable<BlackFlowSpireTopiaBehavior> Discover()
    {
        foreach (var type in typeof(BlackFlowSpireTopiaBehavior).Assembly.GetTypes())
        {
            if (type.IsAbstract || !(type.IsSubclassOf(typeof(BlackFlowSpirePractopiaBehavior))
                || type.IsSubclassOf(typeof(BlackFlowSpireSubPractopiaBehavior))
                || type.IsSubclassOf(typeof(BlackFlowSpireUtopiaBehavior)))) continue;
            yield return (BlackFlowSpireTopiaBehavior)Activator.CreateInstance(type, nonPublic: true)!;
        }
    }

    private static Dictionary<string, TBehavior> Index<TBehavior>(
        IEnumerable<TBehavior> behaviors, Func<TBehavior, string> getKey, string label)
        where TBehavior : BlackFlowSpireTopiaBehavior
    {
        var byKey = new Dictionary<string, TBehavior>(StringComparer.Ordinal);
        foreach (var behavior in behaviors)
        {
            var key = getKey(behavior);
            if (!byKey.TryAdd(key, behavior))
                throw new InvalidOperationException($"Duplicate {label} '{key}': "
                    + $"{byKey[key].GetType().Name} and {behavior.GetType().Name}.");
        }
        return byKey;
    }
}
