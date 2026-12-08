using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Topia;

public static class BlackFlowSpireTopiaRules
{
    public static BlackFlowSpireTopiaPositiveKind GetNodeTopiaKind(BlackFlowSpireMap map, int nodeId)
    {
        if (map.Topia is not { Cleared: false } topia || !topia.AffectedNodeIds.Contains(nodeId)
            || BlackFlowSpireTopiaCatalog.FindPractopia(topia.PractopiaId) is not { } main)
            return BlackFlowSpireTopiaPositiveKind.None;
        return main.IsPositive ? BlackFlowSpireTopiaPositiveKind.Good : BlackFlowSpireTopiaPositiveKind.Bad;
    }

    public static bool IsTopiaEye(BlackFlowSpireMap map, int nodeId) =>
        GetNodeTopiaKind(map, nodeId) == BlackFlowSpireTopiaPositiveKind.Bad && map.Topia?.EyeNodeId == nodeId;

    public static IReadOnlyList<BlackFlowSpireTopiaAreaTile> ComputeAreaTiles(BlackFlowSpireMap map)
    {
        if (map.Topia is not { Cleared: false } topia || string.IsNullOrEmpty(topia.PractopiaId)
            || topia.AffectedNodeIds.Count == 0) return [];

        var affected = topia.AffectedNodeIds.ToHashSet();
        var cells = map.Nodes.Where(node => affected.Contains(node.Id)).Select(node => (node.X, node.Y)).ToHashSet();
        var tiles = new List<BlackFlowSpireTopiaAreaTile>();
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
        IsTopiaEye(map, completedNodeId) && ClearTopia(map, progress);

    public static void RecordAffectedNodeTransit(BlackFlowSpireMap map, int nodeId) => RecordAffectedNodeTransit(map, nodeId, null);

    internal static void RecordAffectedNodeTransit(BlackFlowSpireMap map, int nodeId, BlackFlowSpireExplorationProgress? progress)
    {
        if (GetNodeTopiaKind(map, nodeId) == BlackFlowSpireTopiaPositiveKind.None) return;
        map.Topia!.TopiaStep++;
        BlackFlowSpireTopiaRegistry.DispatchAffectedNodePassed(map, progress, nodeId);
    }

    public static BlackFlowSpireTopiaState ApplyTopia(BlackFlowSpireMap map, string practopiaId, string? subPractopiaId = null,
        int? seedOffset = null)
    {
        var main = BlackFlowSpireTopiaCatalog.FindPractopia(practopiaId)
            ?? throw new ArgumentException($"Unknown Practopia: {practopiaId}.", nameof(practopiaId));
        var sub = subPractopiaId == null ? null : BlackFlowSpireTopiaCatalog.FindSubPractopia(subPractopiaId)
            ?? throw new ArgumentException($"Unknown Sub-Practopia: {subPractopiaId}.", nameof(subPractopiaId));
        var stream = seedOffset.HasValue ? FormattableString.Invariant($"weather/{seedOffset.Value}") : "weather";
        return ApplyTopia(map, main, sub, new StableRandom(map.Seed, map.ActIndex, stream));
    }

    internal static BlackFlowSpireTopiaState ApplyTopia(BlackFlowSpireMap map, BlackFlowSpirePractopiaDefinition main,
        BlackFlowSpireSubPractopiaDefinition? sub, StableRandom random)
    {
        var centers = map.Nodes.Where(node => node.Id != map.StartNodeId && node.Id != map.BossNodeId
                && node.Kind is not (BlackFlowSpireNodeKind.Boss or BlackFlowSpireNodeKind.Exit)
                && (main.IsPositive || !node.Completed || node.Repeatable))
            .OrderBy(node => node.Id).ToList();
        if (centers.Count == 0) throw new InvalidOperationException("No eligible node can anchor this Practopia on the current floor.");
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

        return map.Topia = new()
        {
            PractopiaId = main.Id, SubPractopiaId = sub?.Id,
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

    public static bool ClearTopia(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress = null)
    {
        if (map.Topia is not { Cleared: false } topia) return false;
        var effects = BlackFlowSpireTopiaRegistry.GetActiveEffects(map);
        var notice = new BlackFlowSpireTopiaClearNotice(topia.PractopiaId, topia.SubPractopiaId);
        if (progress != null) progress.PendingTopiaClear = notice;
        map.Topia = new()
        {
            PractopiaId = topia.PractopiaId, SubPractopiaId = topia.SubPractopiaId,
            TopiaStep = topia.TopiaStep, Cleared = true
        };
        BlackFlowSpireTopiaRegistry.DispatchTopiaCleared(effects, map, progress, notice);
        return true;
    }

    public static bool SetUtopia(BlackFlowSpireMap map, string? utopiaId)
    {
        if (utopiaId != null && BlackFlowSpireTopiaCatalog.FindUtopia(utopiaId) == null)
            throw new ArgumentException($"Unknown Utopia: {utopiaId}.", nameof(utopiaId));
        if (utopiaId == null ? map.Utopias.Count == 0 : map.Utopias.Count == 1 && map.Utopias[0] == utopiaId)
            return false;
        map.Utopias = utopiaId == null ? [] : [utopiaId];
        return true;
    }
}
