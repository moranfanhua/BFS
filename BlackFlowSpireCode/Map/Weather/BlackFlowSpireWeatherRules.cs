using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Map.Weather;

public static class BlackFlowSpireWeatherRules
{
    public static BlackFlowSpireWeatherPositiveKind GetNodeWeatherKind(BlackFlowSpireMap map, int nodeId)
    {
        if (map.Weather is not { Cleared: false } weather || !weather.AffectedNodeIds.Contains(nodeId)
            || BlackFlowSpireWeatherCatalog.FindMain(weather.MainWeatherId) is not { } main)
            return BlackFlowSpireWeatherPositiveKind.None;
        return main.IsPositive ? BlackFlowSpireWeatherPositiveKind.Good : BlackFlowSpireWeatherPositiveKind.Bad;
    }

    public static bool IsWeatherEye(BlackFlowSpireMap map, int nodeId) =>
        GetNodeWeatherKind(map, nodeId) == BlackFlowSpireWeatherPositiveKind.Bad && map.Weather?.EyeNodeId == nodeId;

    public static IReadOnlyList<BlackFlowSpireWeatherAreaTile> ComputeAreaTiles(BlackFlowSpireMap map)
    {
        if (map.Weather is not { Cleared: false } weather || string.IsNullOrEmpty(weather.MainWeatherId)
            || weather.AffectedNodeIds.Count == 0) return [];

        var affected = weather.AffectedNodeIds.ToHashSet();
        var cells = map.Nodes.Where(node => affected.Contains(node.Id)).Select(node => (node.X, node.Y)).ToHashSet();
        var tiles = new List<BlackFlowSpireWeatherAreaTile>();
        // RL06DungeonWeatherAreaAspectBuilder._CalFlatId assigns one bit to each corner.
        for (var gx = 0; gx <= map.Options.Width; gx++)
        for (var gy = 0; gy <= map.Options.Height; gy++)
        {
            var mask = (cells.Contains((gx - 1, gy - 1)) ? 1 : 0)
                | (cells.Contains((gx, gy - 1)) ? 2 : 0)
                | (cells.Contains((gx, gy)) ? 4 : 0)
                | (cells.Contains((gx - 1, gy)) ? 8 : 0);
            if (mask != 0) tiles.Add(new(gx, gy, mask));
        }
        return tiles;
    }

    public static bool TryClearOnNodeCompleted(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, int completedNodeId) =>
        IsWeatherEye(map, completedNodeId) && ClearWeather(map, progress);

    public static void RecordAffectedNodeTransit(BlackFlowSpireMap map, int nodeId) => RecordAffectedNodeTransit(map, nodeId, null);

    internal static void RecordAffectedNodeTransit(BlackFlowSpireMap map, int nodeId, BlackFlowSpireExplorationProgress? progress)
    {
        if (GetNodeWeatherKind(map, nodeId) == BlackFlowSpireWeatherPositiveKind.None) return;
        map.Weather!.WeatherStep++;
        BlackFlowSpireWeatherEffectRegistry.DispatchAffectedNodePassed(map, progress, nodeId);
    }

    public static BlackFlowSpireWeatherState ApplyWeather(BlackFlowSpireMap map, string mainWeatherId, string? subWeatherId = null,
        int? seedOffset = null)
    {
        var main = BlackFlowSpireWeatherCatalog.FindMain(mainWeatherId)
            ?? throw new ArgumentException($"Unknown main weather: {mainWeatherId}.", nameof(mainWeatherId));
        var sub = subWeatherId == null ? null : BlackFlowSpireWeatherCatalog.FindSub(subWeatherId)
            ?? throw new ArgumentException($"Unknown sub weather: {subWeatherId}.", nameof(subWeatherId));
        var stream = seedOffset.HasValue ? FormattableString.Invariant($"weather/{seedOffset.Value}") : "weather";
        return ApplyWeather(map, main, sub, new StableRandom(map.Seed, map.ActIndex, stream));
    }

    internal static BlackFlowSpireWeatherState ApplyWeather(BlackFlowSpireMap map, BlackFlowSpireMainWeatherDefinition main,
        BlackFlowSpireSubWeatherDefinition? sub, StableRandom random)
    {
        var centers = map.Nodes.Where(node => node.Id != map.StartNodeId && node.Id != map.BossNodeId
                && node.Kind is not (BlackFlowSpireNodeKind.Boss or BlackFlowSpireNodeKind.Exit)
                && (main.IsPositive || !node.Completed || node.Repeatable))
            .OrderBy(node => node.Id).ToList();
        if (centers.Count == 0) throw new InvalidOperationException("No eligible node can anchor this weather on the current floor.");
        random.Shuffle(centers);
        if (!main.IsPositive)
            centers = centers.OrderByDescending(node => node.Kind is BlackFlowSpireNodeKind.Combat or BlackFlowSpireNodeKind.Event).ToList();

        var targetSize = 8 + random.Next(7);
        var minimumSize = Math.Min(8, map.Nodes.Count - 1);
        var byId = map.Nodes.ToDictionary(node => node.Id);
        var center = centers[0];
        List<int> area = [];
        foreach (var candidate in centers)
        {
            // Try both sides of the start when removing it divides the graph.
            area = Cover(byId, candidate.Id, targetSize, excludedId: map.StartNodeId);
            if (area.Count < minimumSize) continue;
            center = candidate;
            break;
        }
        if (area.Count < minimumSize) area = Cover(byId, center.Id, targetSize, excludedId: null);

        return map.Weather = new()
        {
            MainWeatherId = main.Id, SubWeatherId = sub?.Id,
            EyeNodeId = main.IsPositive ? null : center.Id, AffectedNodeIds = area
        };
    }

    private static List<int> Cover(Dictionary<int, BlackFlowSpireNode> nodes, int centerId, int targetSize, int? excludedId)
    {
        var covered = new List<int>(targetSize) { centerId };
        var seen = new HashSet<int> { centerId };
        for (var i = 0; i < covered.Count && covered.Count < targetSize; i++)
        {
            foreach (var neighbor in nodes[covered[i]].Neighbors.Order())
            {
                if (neighbor == excludedId || !seen.Add(neighbor)) continue;
                covered.Add(neighbor);
                if (covered.Count == targetSize) break;
            }
        }
        return covered;
    }

    public static bool ClearWeather(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress = null)
    {
        if (map.Weather is not { Cleared: false } weather) return false;
        var effects = BlackFlowSpireWeatherEffectRegistry.GetActiveEffects(map);
        var notice = new BlackFlowSpireWeatherClearNotice(weather.MainWeatherId, weather.SubWeatherId);
        if (progress != null) progress.PendingWeatherClear = notice;
        map.Weather = new()
        {
            MainWeatherId = weather.MainWeatherId, SubWeatherId = weather.SubWeatherId,
            WeatherStep = weather.WeatherStep, Cleared = true
        };
        BlackFlowSpireWeatherEffectRegistry.DispatchWeatherCleared(effects, map, progress, notice);
        return true;
    }

    public static bool SetVariation(BlackFlowSpireMap map, string? variationId)
    {
        if (variationId != null && BlackFlowSpireWeatherCatalog.FindVariation(variationId) == null)
            throw new ArgumentException($"Unknown variation: {variationId}.", nameof(variationId));
        if (variationId == null ? map.Variations.Count == 0 : map.Variations.Count == 1 && map.Variations[0] == variationId)
            return false;
        map.Variations = variationId == null ? [] : [variationId];
        return true;
    }
}
