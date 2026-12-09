using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Topia;

public static class BlackFlowSpireTopiaRules
{
    private static BlackFlowSpireTopiaState? AffectedTopia(BlackFlowSpireMap? map, int nodeId) =>
        map?.Topia is { Cleared: false } topia && topia.AffectedNodeIds.Contains(nodeId) ? topia : null;

    internal static (BlackFlowSpirePractopiaBehavior? Behavior, int Level) GetPractopia(BlackFlowSpireMap? map, int nodeId)
    {
        if (BlackFlowSpireTopiaCatalog.FindPractopia(AffectedTopia(map, nodeId)?.PractopiaId) is not { } definition)
            return default;
        return (BlackFlowSpireTopiaRegistry.FindPractopiaBehavior(definition.Type), definition.Level);
    }

    internal static (BlackFlowSpirePractopiaBehavior? Behavior, int Level) GetCurrentPractopia(BlackFlowSpireMap? map) =>
        map == null ? default : GetPractopia(map, map.PositionNodeId);

    public static bool MasksNodeInfo(BlackFlowSpireMap map, int nodeId) =>
        GetPractopia(map, nodeId).Behavior?.MasksNodeInfo == true;

    internal static int PartSaleGold(BlackFlowSpireMap? map, int baseGold)
    {
        var (behavior, level) = GetCurrentPractopia(map);
        return (int)Math.Floor(baseGold * (behavior?.GetPartSaleMultiplier(level) ?? 1m));
    }

    internal static int ShopSlotCount(BlackFlowSpireMap map, int nodeId, int stockCount)
    {
        var (behavior, level) = GetPractopia(map, nodeId);
        return stockCount == 0 ? 0 : Math.Max(1, stockCount - (behavior?.GetShopSlotReduction(level) ?? 0));
    }

    internal static bool IsPenaltyTurn(int turnNumber, int interval) =>
        interval > 0 && turnNumber > 0 && turnNumber % interval == 0;

    internal static decimal HandDraw(BlackFlowSpireMap? map, int turnNumber, decimal drawCount)
    {
        var (behavior, level) = GetCurrentPractopia(map);
        return IsPenaltyTurn(turnNumber, behavior?.GetDrawPenaltyIntervalTurns(level) ?? 0)
            ? Math.Max(1m, drawCount - 1m) : drawCount;
    }

    internal static int EnergyLoss(BlackFlowSpireMap? map, int turnNumber, int energy)
    {
        var (behavior, level) = GetCurrentPractopia(map);
        return energy > 1 && IsPenaltyTurn(turnNumber, behavior?.GetEnergyLossIntervalTurns(level) ?? 0) ? 1 : 0;
    }

    internal static int CombatStartLifeLoss(int hp, decimal fraction) =>
        Math.Min(Math.Max(0, hp - 1), (int)Math.Floor(hp * fraction));

    internal static T? ChooseSandstormAlly<T>(BlackFlowSpireMap map, int step, IReadOnlyList<T> allies) where T : class =>
        allies.Count == 0 ? null : allies[new StableRandom(map.Seed, map.ActIndex,
            FormattableString.Invariant($"topia-sandstorm/v1/{step}")).Next(allies.Count)];

    internal static decimal SandstormAttackMultiplier<T>(T? affectedAlly, T dealer, decimal penalty) where T : class =>
        ReferenceEquals(affectedAlly, dealer) ? 1m - penalty : 1m;

    internal static BlackFlowSpireShopPartDefinition? VictoryPart(BlackFlowSpireMap map, int step)
    {
        var (behavior, level) = GetCurrentPractopia(map);
        if (behavior?.GrantsRandomPartOnVictory(level) != true) return null;
        var pool = BlackFlowSpireShopParts.All;
        var random = new StableRandom(map.Seed, map.ActIndex, FormattableString.Invariant($"topia-victory-part/v1/{map.PositionNodeId}/{step}"));
        return pool[random.Next(pool.Count)];
    }

    private static IEnumerable<BlackFlowSpireUtopiaBehavior> ActiveUtopias(BlackFlowSpireMap map) =>
        map.Utopias.Distinct(StringComparer.Ordinal).Select(BlackFlowSpireTopiaRegistry.FindUtopiaBehavior)
            .OfType<BlackFlowSpireUtopiaBehavior>();

    public static decimal GetAllyDamageMultiplier(BlackFlowSpireMap map, bool isFrontlineEnemy) =>
        ActiveUtopias(map).Aggregate(1m, (multiplier, behavior) => multiplier * behavior.GetAllyDamageMultiplier(isFrontlineEnemy));

    public static int SkillCostDiscount(BlackFlowSpireMap map) => ActiveUtopias(map).Sum(behavior => behavior.SkillCostDiscount);
    public static bool CyclesHandOnSkillPlay(BlackFlowSpireMap map) => ActiveUtopias(map).Any(behavior => behavior.CyclesHandOnSkillPlay);
    public static decimal EndTurnLifeLossFraction(BlackFlowSpireMap map) => ActiveUtopias(map).Sum(behavior => behavior.EndTurnLifeLossFraction);
    public static int GetAllySpeedBonus(BlackFlowSpireMap map, bool hasOtherAliveAlly) =>
        ActiveUtopias(map).Sum(behavior => behavior.GetAllySpeedBonus(hasOtherAliveAlly));

    public static bool RefreshesUnvisitedNodesOnMove(BlackFlowSpireMap map) => ActiveUtopias(map).Any(behavior => behavior.RefreshesUnvisitedNodesOnMove);
    public static bool ForcesResidentStronghold(BlackFlowSpireMap map) => ActiveUtopias(map).Any(behavior => behavior.ForcesResidentStronghold);
    public static int ExtraResidentCount(BlackFlowSpireMap map) => ActiveUtopias(map).Sum(behavior => behavior.ExtraResidentCount);
    public static int NodeCompletionOriginium(BlackFlowSpireMap map) => ActiveUtopias(map).Sum(behavior => behavior.NodeCompletionOriginium);
    public static decimal EnemyStatBonusPerOriginium(BlackFlowSpireMap map) => ActiveUtopias(map).Sum(behavior => behavior.EnemyStatBonusPerOriginium);
    public static decimal EnemyStatMultiplier(BlackFlowSpireMap map, int originium) => 1m + EnemyStatBonusPerOriginium(map) * originium;
    public static int PlayedCardLockChancePercent(BlackFlowSpireMap map) => ActiveUtopias(map).Sum(behavior => behavior.PlayedCardLockChancePercent);
    public static int SacrificeCompletionOriginium(BlackFlowSpireMap map) => ActiveUtopias(map).Sum(behavior => behavior.SacrificeCompletionOriginium);

    internal static int CompletionOriginium(BlackFlowSpireMap map, int nodeId, BlackFlowSpireNodeContent completedContent) =>
        nodeId == map.StartNodeId ? 0 : NodeCompletionOriginium(map)
            + (completedContent == BlackFlowSpireNodeContent.Sacrifice ? SacrificeCompletionOriginium(map) : 0);

    internal static void QueueCompletionGold(BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireCollectibleInventory inventory, int goldPerOriginium)
    {
        inventory.PendingGold = checked(inventory.PendingGold + progress.PendingTopiaOriginium * goldPerOriginium);
        progress.PendingTopiaOriginium = 0;
    }

    internal static StableRandom NodeRefreshRandom(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) =>
        new(map.Seed, map.ActIndex, FormattableString.Invariant($"utopia-refresh/v1/{progress.StepsTaken}"));

    public static void RefreshUnvisitedNodes(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (!RefreshesUnvisitedNodesOnMove(map)) return;
        var random = NodeRefreshRandom(map, progress);
        // Keeping each occupied node's stronghold preserves the residents' home references.
        var residentHomes = map.RoamingResidents.Select(resident => resident.StrongholdNodeId).ToHashSet();
        foreach (var node in map.Nodes.OrderBy(node => node.Id))
        {
            if (node.Id == map.StartNodeId || node.Id == map.BossNodeId || node.Id == map.PositionNodeId
                || node.Visited || progress.HistoryIndexes.ContainsKey(node.Id) || node.Completed
                || node.Kind is BlackFlowSpireNodeKind.Boss or BlackFlowSpireNodeKind.Exit
                || node.Content == BlackFlowSpireNodeContent.Door || node.PairedNodeId.HasValue
                || BlackFlowSpireResidentRules.Occupant(map, node.Id) != null || residentHomes.Contains(node.Id)) continue;
            BlackFlowSpireMapGenerator.RerollNode(node, map.Options, map.ActIndex, random);
        }
    }

    public static IReadOnlyList<int> RollLockedDeckIndexes(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        ulong playerId, IEnumerable<int> playedDeckIndexes)
    {
        var chance = PlayedCardLockChancePercent(map);
        if (chance <= 0) return [];
        return playedDeckIndexes.Where(index => index >= 0).Distinct().Order()
            .Where(index => new StableRandom(map.Seed, map.ActIndex,
                FormattableString.Invariant($"utopia-spiral/v1/{progress.StepsTaken}/{playerId}/{index}")).Next(100) < chance)
            .ToArray();
    }

    internal static bool UpdateLockedDeckIndexes(BlackFlowSpireExplorationProgress progress, ulong playerId, int index, bool removed)
    {
        if (!progress.UtopiaLockedDeckIndexes.TryGetValue(playerId, out var locks) || !locks.Any(locked => locked >= index))
            return false;
        var updated = locks.Where(locked => !removed || locked != index)
            .Select(locked => locked < index ? locked : locked + (removed ? -1 : 1)).ToList();
        if (updated.Count == 0) progress.UtopiaLockedDeckIndexes.Remove(playerId);
        else progress.UtopiaLockedDeckIndexes[playerId] = updated;
        return true;
    }

    public static BlackFlowSpireTopiaPositiveKind GetNodeTopiaKind(BlackFlowSpireMap map, int nodeId)
    {
        if (AffectedTopia(map, nodeId) is not { } topia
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
        if (AffectedTopia(map, nodeId) is not { } topia) return;
        if (progress != null && topia.SubPractopiaId is { } subId
            && BlackFlowSpireTopiaRegistry.FindSubPractopiaBehavior(subId) is { } sub)
            progress.PendingTopiaTransit = progress.PendingTopiaTransit.Add(sub);
        if (BlackFlowSpireTopiaCatalog.FindPractopia(topia.PractopiaId) == null) return;
        topia.TopiaStep++;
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
        {
            var eliteCenters = centers.Where(node => node.Content == BlackFlowSpireNodeContent.EliteCombat).ToList();
            centers = eliteCenters.Count > 0
                ? eliteCenters
                : centers.OrderByDescending(node => node.Kind == BlackFlowSpireNodeKind.Combat).ToList();
        }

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
