using System.Collections.Concurrent;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Map.Weather;

public interface IBlackFlowSpireWeatherEffect
{
    string EffectId { get; }
    void OnFloorEntered(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) { }
    void OnAffectedNodePassed(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress, int nodeId) { }
    void OnNodeCompleted(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, int nodeId) { }
    void OnWeatherCleared(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress, BlackFlowSpireWeatherClearNotice notice) { }
}

public static class BlackFlowSpireWeatherEffectRegistry
{
    private static readonly ConcurrentDictionary<string, IBlackFlowSpireWeatherEffect> Effects = new(StringComparer.Ordinal);

    public static bool Register(IBlackFlowSpireWeatherEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        ArgumentException.ThrowIfNullOrWhiteSpace(effect.EffectId);
        return Effects.TryAdd(effect.EffectId, effect);
    }

    public static bool Unregister(string effectId) => Effects.TryRemove(effectId, out _);

    public static IBlackFlowSpireWeatherEffect? Find(string? effectId) => effectId == null ? null : Effects.GetValueOrDefault(effectId);

    public static IReadOnlyList<IBlackFlowSpireWeatherEffect> GetActiveEffects(BlackFlowSpireMap map, int? nodeId = null)
    {
        var active = new List<IBlackFlowSpireWeatherEffect>();
        if (map.Weather is { Cleared: false } weather && BlackFlowSpireWeatherCatalog.FindMain(weather.MainWeatherId) is { } main
            && (!nodeId.HasValue || weather.AffectedNodeIds.Contains(nodeId.Value)))
        {
            // A level-specific registration takes precedence over a registration shared by the whole main type.
            if ((Find(main.Id) ?? Find(main.Type)) is { } mainEffect) active.Add(mainEffect);
            if (BlackFlowSpireWeatherCatalog.FindSub(weather.SubWeatherId) is { } sub && Find(sub.Id) is { } subEffect)
                active.Add(subEffect);
        }
        foreach (var id in map.Variations.Distinct(StringComparer.Ordinal))
            if (BlackFlowSpireWeatherCatalog.FindVariation(id) is { } variation && Find(variation.Id) is { } effect)
                active.Add(effect);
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

    internal static void DispatchWeatherCleared(IReadOnlyList<IBlackFlowSpireWeatherEffect> effects, BlackFlowSpireMap map,
        BlackFlowSpireExplorationProgress? progress, BlackFlowSpireWeatherClearNotice notice)
    {
        foreach (var effect in effects) effect.OnWeatherCleared(map, progress, notice);
    }
}
