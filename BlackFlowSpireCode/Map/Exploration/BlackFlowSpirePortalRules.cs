using System.Text.Json.Serialization;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Map.Exploration;

[JsonConverter(typeof(JsonStringEnumConverter<BlackFlowSpirePortalStage>))]
public enum BlackFlowSpirePortalStage { Entry, Paid, NoPart, Declined }

public enum BlackFlowSpirePortalArchetype { Combat, RandomRoll, Resident, UniformCombat, DuelTrial, Sacrifice }

public sealed record BlackFlowSpirePortalDefinition(string GroupId, string ZoneId, string UtopiaId, string FogColor);

public sealed class BlackFlowSpirePortalProgress
{
    public int NodeId { get; set; }
    public string GroupId { get; set; } = "";
    public string ZoneId { get; set; } = "";
    public string UtopiaId { get; set; } = "";
    public string FogColor { get; set; } = "red";
    public BlackFlowSpirePortalStage Stage { get; set; }
    public List<int> OfferedPartIds { get; set; } = [];
}

public sealed class BlackFlowSpirePortalSession
{
    public int SourceActIndex { get; set; }
    public int SourceNodeId { get; set; }
    public string PortalZoneId { get; set; } = "";
    public string UtopiaId { get; set; } = "";
    public required BlackFlowSpireMap Map { get; set; }
    public required BlackFlowSpireExplorationProgress Progress { get; set; }
}

// Mirrors details.rogue_6.gameConst.portalZones, choiceScenes.scene_ro6_portal*,
// and RL06GridZoneStepZeroDialog (rogue_6_portal_step_zero_dialog.prefab).
public static class BlackFlowSpirePortalRules
{
    public const int DefaultPortalWidth = 5;
    public const int DefaultPortalHeight = 5;
    public const int DefaultPortalNodeCount = 15;
    public const int DefaultPortalInitialActionPoints = 3;
    public const int DefaultPortalRevealRadius = 2;
    public const int DefaultPortalExtraConnections = 3;
    public const int MaximumPartChoices = 3;

    public const int ActionDecline = -1;
    public const int ActionNoPart = -2;
    public const int ActionTeleport = -3;
    public const int ActionLeave = -4;

    public static IReadOnlyList<BlackFlowSpirePortalDefinition> AllDefinitions { get; } = Array.AsReadOnly<BlackFlowSpirePortalDefinition>(
    [
        new("1a", "zone_portal_normal_1_1", "variation_1", "red"),
        new("1b", "zone_portal_normal_1_2", "variation_1", "red"),
        new("2a", "zone_portal_normal_2_1", "variation_2", "red"),
        new("2b", "zone_portal_normal_2_2", "variation_2", "red"),
        new("3a", "zone_portal_normal_3_1", "variation_3", "red"),
        new("3b", "zone_portal_normal_3_2", "variation_3", "red"),
        new("4a", "zone_portal_normal_4_1", "variation_4", "red"),
        new("4b", "zone_portal_normal_4_2", "variation_4", "red"),
        new("5a", "zone_portal_normal_5_1", "variation_5", "blue"),
        new("5b", "zone_portal_normal_5_2", "variation_5", "blue"),
        new("5c", "zone_portal_normal_5_3", "variation_5", "blue"),
        new("6a", "zone_portal_normal_6_1", "variation_6", "green"),
        new("6b", "zone_portal_normal_6_2", "variation_6", "green"),
        new("6c", "zone_portal_normal_6_3", "variation_6", "green"),
        new("7a", "zone_portal_normal_7_1", "variation_7", "gold"),
        new("7b", "zone_portal_normal_7_2", "variation_7", "gold"),
        new("8a", "zone_portal_normal_8_1", "variation_8", "orange"),
        new("8b", "zone_portal_normal_8_2", "variation_8", "orange"),
        new("9", "zone_portal_normal_9", "variation_9", "purple")
    ]);

    public static BlackFlowSpirePortalDefinition FindByZoneId(string? zoneId) =>
        AllDefinitions.FirstOrDefault(definition => definition.ZoneId == zoneId) ?? AllDefinitions[0];

    public static BlackFlowSpirePortalArchetype ArchetypeFor(string? zoneId) => FindByZoneId(zoneId).FogColor switch
    {
        "red" => BlackFlowSpirePortalArchetype.Combat,
        "blue" => BlackFlowSpirePortalArchetype.RandomRoll,
        "green" => BlackFlowSpirePortalArchetype.Resident,
        "gold" => BlackFlowSpirePortalArchetype.UniformCombat,
        "orange" => BlackFlowSpirePortalArchetype.DuelTrial,
        "purple" => BlackFlowSpirePortalArchetype.Sacrifice,
        _ => BlackFlowSpirePortalArchetype.RandomRoll
    };

    public static bool UsesUniformCombatStage(BlackFlowSpireMap map) =>
        map.IsPortal && ArchetypeFor(map.PortalZoneId) == BlackFlowSpirePortalArchetype.UniformCombat;

    public static bool IsChoice(BlackFlowSpireMap map, BlackFlowSpireNode node) =>
        !map.IsPortal && node.Content == BlackFlowSpireNodeContent.Portal && !node.Completed
        && BlackFlowSpireResidentRules.Occupant(map, node.Id) == null;

    public static bool IsPending(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) =>
        progress.PendingNodeId == map.PositionNodeId && IsChoice(map, map.GetNode(map.PositionNodeId));

    public static bool IsStepZeroPending(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) =>
        map.IsPortal && progress.PortalStepZeroPending;

    public static bool BlocksMapClose(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        bool animateOut, bool isTraveling, bool canContinueRun) =>
        IsStepZeroPending(map, progress) && animateOut && !isTraveling && canContinueRun;

    public static bool WouldTriggerStepZeroAfterMove(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireTravelRoute route) =>
        map.IsPortal && !progress.PortalStepZeroPending && !progress.PendingNodeId.HasValue
        && route.ActionPointCost > 0
        && progress.ActionPointsRemaining - route.ActionPointCost
            + route.ArrivalActionPointGain
            + BlackFlowSpireVantageRules.ArrivalActionPointGain(map, route.NodeIds[^1]) == 0;

    private static bool CanBeginStepZero(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory? inventory)
    {
        var current = map.GetNode(map.PositionNodeId);
        return map.IsPortal && inventory?.IsOverloaded != true && !progress.PortalStepZeroPending
            && !progress.PendingNodeId.HasValue && current.Completed;
    }

    public static bool TryBeginStepZero(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory? inventory = null)
    {
        if (progress.ActionPointsRemaining != 0 || !CanBeginStepZero(map, progress, inventory)) return false;
        progress.PortalStepZeroPending = true;
        return true;
    }

    public static bool CanExhaust(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory inventory) =>
        progress.ActionPointsRemaining > 0 && CanBeginStepZero(map, progress, inventory);

    public static bool TryExhaust(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory inventory)
    {
        if (!CanExhaust(map, progress, inventory)) return false;
        progress.ActionPointsRemaining = 0;
        progress.PortalStepZeroPending = true;
        return true;
    }

    public static bool Prepare(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory engine)
    {
        if (!IsPending(map, progress)) return false;
        var nodeId = map.PositionNodeId;
        if (progress.PortalProgress is { } existing && existing.NodeId == nodeId)
        {
            // Keep offered parts aligned with the live inventory while still on the entry page.
            if (existing.Stage == BlackFlowSpirePortalStage.Entry)
            {
                var available = engine.Parts.Where(part => part.RemainingUses > 0).Select(part => part.Id).ToHashSet();
                var filtered = existing.OfferedPartIds.Where(available.Contains).ToList();
                if (filtered.Count != existing.OfferedPartIds.Count)
                {
                    existing.OfferedPartIds = filtered;
                    return true;
                }
            }
            return false;
        }

        var eligible = AllDefinitions.Where(definition =>
            BlackFlowSpireTopiaRegistry.FindUtopiaBehavior(definition.UtopiaId)
                is { } behavior && behavior.IsEligibleForRandomPool(map.Options.IsMultiplayer)).ToArray();
        if (eligible.Length == 0) eligible = AllDefinitions.ToArray();

        var random = new StableRandom(map.Seed, map.ActIndex, $"portal-entry/v1/{nodeId}");
        var chosen = eligible[random.Next(eligible.Length)];
        var partIds = engine.Parts.Where(part => part.RemainingUses > 0).Select(part => part.Id).ToList();
        random.Shuffle(partIds);
        progress.PortalProgress = new BlackFlowSpirePortalProgress
        {
            NodeId = nodeId,
            GroupId = chosen.GroupId,
            ZoneId = chosen.ZoneId,
            UtopiaId = chosen.UtopiaId,
            FogColor = chosen.FogColor,
            Stage = BlackFlowSpirePortalStage.Entry,
            OfferedPartIds = partIds.Take(MaximumPartChoices).ToList()
        };
        return true;
    }

    public static bool TryPayPart(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory engine, int partId)
    {
        if (!IsPending(map, progress) || progress.PortalProgress is not { Stage: BlackFlowSpirePortalStage.Entry } portal
            || portal.NodeId != map.PositionNodeId)
            return false;
        if (!portal.OfferedPartIds.Contains(partId)) return false;
        var part = engine.Parts.FirstOrDefault(candidate => candidate.Id == partId && candidate.RemainingUses > 0);
        if (part == null) return false;
        engine.Discard(part.Id);
        portal.Stage = BlackFlowSpirePortalStage.Paid;
        return true;
    }

    public static bool TrySelectNoPart(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory engine)
    {
        if (!IsPending(map, progress) || progress.PortalProgress is not { Stage: BlackFlowSpirePortalStage.Entry } portal
            || portal.NodeId != map.PositionNodeId)
            return false;
        if (portal.OfferedPartIds.Any(id => engine.Parts.Any(part => part.Id == id && part.RemainingUses > 0)))
            return false;
        portal.Stage = BlackFlowSpirePortalStage.NoPart;
        return true;
    }

    public static bool TryDecline(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (!IsPending(map, progress) || progress.PortalProgress is not { Stage: BlackFlowSpirePortalStage.Entry } portal
            || portal.NodeId != map.PositionNodeId)
            return false;
        portal.Stage = BlackFlowSpirePortalStage.Declined;
        return true;
    }

    public static bool TryLeave(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (!IsPending(map, progress) || progress.PortalProgress is not { } portal || portal.NodeId != map.PositionNodeId)
            return false;
        if (portal.Stage is not (BlackFlowSpirePortalStage.NoPart or BlackFlowSpirePortalStage.Declined))
            return false;
        CompletePortalNode(map, progress);
        return true;
    }

    public static BlackFlowSpirePortalSession? TryBeginTeleport(BlackFlowSpireMap mainMap,
        BlackFlowSpireExplorationProgress mainProgress)
    {
        if (!IsPending(mainMap, mainProgress) || mainProgress.PortalProgress is not { Stage: BlackFlowSpirePortalStage.Paid } portal
            || portal.NodeId != mainMap.PositionNodeId)
            return null;
        var zoneId = portal.ZoneId;
        var utopiaId = portal.UtopiaId;
        var sourceNodeId = portal.NodeId;
        CompletePortalNode(mainMap, mainProgress);

        var portalMap = GeneratePortalMap(mainMap.Seed, mainMap.ActIndex, sourceNodeId, zoneId, utopiaId,
            mainMap.Options.IsMultiplayer);
        var portalProgress = BlackFlowSpireTravelRules.CreateProgress(portalMap);
        BlackFlowSpireTravelRules.EnterFloor(portalMap, portalProgress);
        return new BlackFlowSpirePortalSession
        {
            SourceActIndex = mainMap.ActIndex,
            SourceNodeId = sourceNodeId,
            PortalZoneId = zoneId,
            UtopiaId = utopiaId,
            Map = portalMap,
            Progress = portalProgress
        };
    }

    private static void CompletePortalNode(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        progress.PendingNodeId = null;
        progress.PortalProgress = null;
        BlackFlowSpireTravelRules.CompleteArrival(map, progress, map.GetNode(map.PositionNodeId));
    }

    internal static void Populate(BlackFlowSpireMap map)
    {
        if (map.IsPortal) return;
        var random = new StableRandom(map.Seed, map.ActIndex, "portal/v1");
        if (random.Next(100) >= map.Options.PortalChancePercent) return;
        var candidates = map.Nodes.Where(node => node.Content == BlackFlowSpireNodeContent.Event).ToArray();
        if (candidates.Length == 0) return;
        candidates[random.Next(candidates.Length)].Content = BlackFlowSpireNodeContent.Portal;
    }

    public static BlackFlowSpireMap GeneratePortalMap(string parentSeed, int actIndex, int sourceNodeId,
        string zoneId, string utopiaId, bool isMultiplayer)
    {
        var archetype = ArchetypeFor(zoneId);
        var portalSeed = $"{parentSeed}/portal/{actIndex}/{sourceNodeId}/{zoneId}";
        var (emptyWeight, combatWeight, eventWeight, elitePercent, regularWeight, rewardWeight, shopWeight) = archetype switch
        {
            // Red (variation_1..4): combat gauntlet.
            BlackFlowSpirePortalArchetype.Combat => (15, 85, 0, 40, 60, 20, 20),
            // Blue (variation_5): matches rollNodeData.zone_portal_normal_5_* (INCIDENT/BATTLE_NORMAL/BATTLE_ELITE/BATTLE_SHOP/WISH).
            BlackFlowSpirePortalArchetype.RandomRoll => (0, 40, 60, 50, 34, 33, 33),
            // Green (variation_6): generous native empty nodes so stronghold + up to 5 roaming residents can spawn.
            BlackFlowSpirePortalArchetype.Resident => (60, 20, 20, 30, 40, 30, 30),
            // Gold (variation_7): uniform single-stage combat layout.
            BlackFlowSpirePortalArchetype.UniformCombat => (15, 85, 0, 0, 60, 20, 20),
            // Orange (variation_8): high-intensity combat/elite trial for deck-locking spiral.
            BlackFlowSpirePortalArchetype.DuelTrial => (15, 85, 0, 60, 60, 20, 20),
            // Purple (variation_9): Lost & Found (Sacrifice) layout.
            BlackFlowSpirePortalArchetype.Sacrifice => (20, 0, 80, 0, 100, 0, 0),
            _ => (20, 45, 35, 35, 40, 30, 30)
        };
        var settings = new BlackFlowSpireGenerationOptions
        {
            Width = DefaultPortalWidth,
            Height = DefaultPortalHeight,
            NodeCount = DefaultPortalNodeCount,
            InitialActionPoints = DefaultPortalInitialActionPoints,
            MoveCost = 1,
            RevealRadius = DefaultPortalRevealRadius,
            MinimumBossDistance = 1,
            ExtraConnections = DefaultPortalExtraConnections,
            EmptyWeight = emptyWeight,
            CombatWeight = combatWeight,
            EventWeight = eventWeight,
            ElitePercent = elitePercent,
            RegularEventWeight = regularWeight,
            RewardWeight = rewardWeight,
            ShopWeight = shopWeight,
            DoorPairChancePercent = 0,
            ResidentStrongholdChancePercent = 0,
            VantagePointChancePercent = 0,
            ShortcutChancePercent = 0,
            RestChancePercent = 0,
            SacrificeChancePercent = 0,
            ExpeditionChancePercent = 0,
            EmployChancePercent = 0,
            PortalChancePercent = 0,
            AssignTopia = false,
            IsPortalMap = true,
            IsMultiplayer = isMultiplayer
        };
        settings.Validate();

        var layout = new StableRandom(portalSeed, actIndex, "portal-layout");
        var content = new StableRandom(portalSeed, actIndex, "portal-content");
        var startX = settings.Width / 2;
        var startY = settings.Height / 2;
        var startId = startY * settings.Width + startX;
        var nodes = new SortedDictionary<int, BlackFlowSpireNode>();

        BlackFlowSpireNode AddNode(int id)
        {
            var node = new BlackFlowSpireNode { Id = id, X = id % settings.Width, Y = id / settings.Width };
            nodes.Add(id, node);
            return node;
        }

        AddNode(startId);
        while (nodes.Count < settings.NodeCount)
        {
            var frontier = new SortedSet<int>();
            foreach (var node in nodes.Values)
                foreach (var neighbor in GetAdjacentIds(node.Id, settings.Width, settings.Height))
                    if (!nodes.ContainsKey(neighbor)) frontier.Add(neighbor);
            var id = frontier.ElementAt(layout.Next(frontier.Count));
            var parents = GetAdjacentIds(id, settings.Width, settings.Height)
                .Where(nodes.ContainsKey).Order().ToList();
            Connect(AddNode(id), nodes[parents[layout.Next(parents.Count)]]);
        }

        var extraEdges = new List<(int A, int B)>();
        foreach (var node in nodes.Values)
            foreach (var neighbor in GetAdjacentIds(node.Id, settings.Width, settings.Height))
                if (node.Id < neighbor && nodes.ContainsKey(neighbor) && !node.Neighbors.Contains(neighbor))
                    extraEdges.Add((node.Id, neighbor));
        layout.Shuffle(extraEdges);
        foreach (var (a, b) in extraEdges.Take(settings.ExtraConnections))
            Connect(nodes[a], nodes[b]);

        var ordinary = nodes.Values.Where(node => node.Id != startId).ToList();
        var kinds = Allocate(ordinary.Count, content,
            (BlackFlowSpireNodeKind.Empty, settings.EmptyWeight),
            (BlackFlowSpireNodeKind.Combat, settings.CombatWeight),
            (BlackFlowSpireNodeKind.Event, settings.EventWeight));
        for (var i = 0; i < ordinary.Count; i++)
            ordinary[i].Kind = kinds[i];

        var combatNodes = ordinary.Where(node => node.Kind == BlackFlowSpireNodeKind.Combat).ToList();
        var combatContents = Allocate(combatNodes.Count, content,
            (BlackFlowSpireNodeContent.NormalCombat, 100 - settings.ElitePercent),
            (BlackFlowSpireNodeContent.EliteCombat, settings.ElitePercent));
        for (var i = 0; i < combatNodes.Count; i++)
            combatNodes[i].Content = combatContents[i];

        var eventNodes = ordinary.Where(node => node.Kind == BlackFlowSpireNodeKind.Event).ToList();
        if (archetype == BlackFlowSpirePortalArchetype.Sacrifice)
        {
            foreach (var ev in eventNodes)
                ev.Content = BlackFlowSpireNodeContent.Sacrifice;
        }
        else
        {
            var eventContents = Allocate(eventNodes.Count, content,
                (BlackFlowSpireNodeContent.Event, settings.RegularEventWeight),
                (BlackFlowSpireNodeContent.Reward, settings.RewardWeight),
                (BlackFlowSpireNodeContent.Shop, settings.ShopWeight));
            for (var i = 0; i < eventNodes.Count; i++)
                eventNodes[i].Content = eventContents[i];

            if (archetype != BlackFlowSpirePortalArchetype.RandomRoll)
                foreach (var trader in eventNodes.Where(node => node.Content == BlackFlowSpireNodeContent.Shop))
                    if (content.Next(2) == 0)
                        trader.Details = new BlackFlowSpireNodeDetailsSource { VisualId = BlackFlowSpireNodeVisuals.SCRAP_SHOP };
        }

        nodes[startId].Revealed = true;
        nodes[startId].Completed = true;
        foreach (var node in nodes.Values) node.Neighbors.Sort();

        var map = new BlackFlowSpireMap
        {
            Seed = portalSeed,
            ActIndex = actIndex,
            IsPortal = true,
            PortalZoneId = zoneId,
            Options = settings,
            StartNodeId = startId,
            BossNodeId = startId,
            PositionNodeId = startId,
            Nodes = nodes.Values.ToList()
        };

        BlackFlowSpireTopiaRules.SetUtopia(map, utopiaId);
        if (BlackFlowSpireTopiaRules.ForcesResidentStronghold(map))
        {
            BlackFlowSpireResidentAssignments.AssignStronghold(map);
            BlackFlowSpireResidentAssignments.Populate(map);
        }
        BlackFlowSpireFog.RevealNearby(map);
        BlackFlowSpireMapValidator.Validate(map);
        return map;
    }

    private static void Connect(BlackFlowSpireNode a, BlackFlowSpireNode b)
    {
        if (!a.Neighbors.Contains(b.Id)) a.Neighbors.Add(b.Id);
        if (!b.Neighbors.Contains(a.Id)) b.Neighbors.Add(a.Id);
    }

    private static IEnumerable<int> GetAdjacentIds(int id, int width, int height)
    {
        var x = id % width;
        var y = id / width;
        if (x > 0) yield return id - 1;
        if (x + 1 < width) yield return id + 1;
        if (y > 0) yield return id - width;
        if (y + 1 < height) yield return id + width;
    }

    private static List<T> Allocate<T>(int count, StableRandom random, params (T Value, int Weight)[] buckets)
    {
        var result = new List<T>(count);
        var total = buckets.Sum(bucket => (long)bucket.Weight);
        var remainders = new List<(T Value, long Remainder)>(buckets.Length);
        foreach (var (value, weight) in buckets)
        {
            var scaled = (long)count * weight;
            var whole = (int)(scaled / total);
            for (var i = 0; i < whole; i++) result.Add(value);
            remainders.Add((value, scaled % total));
        }
        random.Shuffle(remainders);
        foreach (var (value, _) in remainders.OrderByDescending(entry => entry.Remainder).Take(count - result.Count))
            result.Add(value);
        random.Shuffle(result);
        return result;
    }
}
