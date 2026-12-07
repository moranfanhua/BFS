using BlackFlowSpire.Map.Collectibles;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Map.Exploration;

public sealed record BlackFlowSpireIncidentProgress(string EventId, int Stage, int[] SelectedChoices);

internal enum IncidentPart { None, Processed, Concept, Natural, CageController, PreciousProcessed }
internal enum IncidentRecruit { None, CommonOrUncommon, Rare }
internal enum IncidentDestination { None, Reveal, Enter }

internal readonly record struct IncidentReward(int Hope = 0, int Gold = 0, int MaxLife = 0, int Shield = 0,
    int ActionPoints = 0, IncidentPart Part = IncidentPart.None, int Collectibles = 0, int FixedCollectible = 0,
    IncidentRecruit Recruit = IncidentRecruit.None, int? Life = null, int HandSize = 0);

internal sealed record IncidentChoice(int Id, string Icon, int[] NextStages, IncidentReward Reward = default,
    int GoldCost = 0, int LifeCost = 0, bool HalfLife = false, IncidentDestination Destination = IncidentDestination.None,
    int ActionPointCost = 0, int ProcessedPartCost = 0, int CollectibleCost = 0, bool RequiresCageController = false,
    int ShowWithCollectible = 0, int HideWithCollectible = 0)
{
    public int TargetLifeCost(int current) => HalfLife ? current / 2 : LifeCost;
}

internal sealed record IncidentDefinition(string Id, string Background, IReadOnlyDictionary<int, IncidentChoice[]> Stages,
    int MinAct = 0, int MaxAct = 4, bool Repeatable = true, int Weight = 100, BlackFlowSpireNodeContent? GuideTarget = null,
    bool IncludedInIncidentPool = true);

internal static class BlackFlowSpireIncidentRules
{
    public const int Leave = 0;
    public const string SurpriseId = "surprise";
    public const int XiaoBajieSurprisePermyriadParts = 325;
    public const int XiaoBajieSurpriseScale = 100_000;

    // Stage 0 denotes scene_ro6_*_enter. Choice and stage numbers follow the source table.
    // A stage with no choices displays the shared result button. An empty destination list closes the event.
    private static readonly IncidentDefinition[] Definitions =
    [
        new("res1", "pic_rogue_6_7", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "population", [1], new(Hope: 3)), new(2, "rogue_6_gold", [2], new(Gold: 100))]
        }),
        new("res2", "pic_rogue_6_8", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "hpmax", [1], new(MaxLife: 3)), new(2, "hpmax", [2], new(Shield: 5)), new(3, "leave", [3])]
        }),
        new("res3", "pic_rogue_6_9", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "scrap_drop", [1], new(Part: IncidentPart.Processed), GoldCost: 40),
                new(2, "scrap_drop", [2], new(Part: IncidentPart.Concept), GoldCost: 40),
                new(3, "scrap_drop", [3], new(Part: IncidentPart.Natural), GoldCost: 40), new(4, "leave", [4])]
        }),
        new("res4", "pic_rogue_6_10", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "ap_drop", [1], new(ActionPoints: 2)),
                new(2, "ap_drop", [2], new(ActionPoints: 5), HalfLife: true), new(3, "leave", [3])]
        }),
        new("res5", "pic_rogue_6_11", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "unknown", [1], new(Collectibles: 1), GoldCost: 40),
                new(2, "unknown", [2], new(Collectibles: 3), GoldCost: 100), new(3, "leave", [3])]
        }),
        new("normal1", "pic_rogue_6_14", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "scrap_drop", [1], new(Part: IncidentPart.CageController), LifeCost: 2),
                new(2, "scrap_drop", [2], new(Part: IncidentPart.CageController), GoldCost: 80), new(3, "leave", [3])]
        }, MinAct: 0, MaxAct: 3, Repeatable: false),
        new("task1", "pic_rogue_6_20", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "member", [1], new(FixedCollectible: 208)), new(2, "leave", [])],
            [1] = [new(3, "unknown", [], Destination: IncidentDestination.Enter),
                new(4, "unknown", [], Destination: IncidentDestination.Reveal)]
        }, Repeatable: false, GuideTarget: BlackFlowSpireNodeContent.BattleSavage),
        new("task2", "pic_rogue_6_21", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "unknown", [1], new(FixedCollectible: 207)), new(2, "leave", [2])],
            [1] = [new(3, "unknown", [], Destination: IncidentDestination.Enter),
                new(4, "unknown", [], Destination: IncidentDestination.Reveal)]
        }, Repeatable: false, GuideTarget: BlackFlowSpireNodeContent.Employ),
        new("normal4", "pic_rogue_6_17", DanceStages(), Repeatable: false),
        new("normal5", "pic_rogue_6_18", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "unknown", [1], new(FixedCollectible: 224), ActionPointCost: 3),
                new(2, "unknown", [2], new(FixedCollectible: 224), ProcessedPartCost: 2),
                new(3, "unknown", [3], new(FixedCollectible: 224), CollectibleCost: 210),
                new(4, "ap_drop", [4], new(ActionPoints: 5), RequiresCageController: true),
                new(5, "ap_drop", [5], new(ActionPoints: 1))]
        }, Repeatable: false),
        new("relic1", "pic_rogue_6_12", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "unknown", [1], new(FixedCollectible: 123)), new(2, "unknown", [2], new(FixedCollectible: 112)),
                new(3, "unknown", [3], new(FixedCollectible: 251)), new(4, "hpmax", [4], new(MaxLife: 2, Life: 0))]
        }, Repeatable: false),
        new("relic2", "pic_rogue_6_13", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "unknown", [1], new(FixedCollectible: 130)), new(2, "unknown", [2], new(FixedCollectible: 131)),
                new(3, "leave", [3])]
        }, Repeatable: false),
        new("hire1", "pic_rogue_6_19", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "stashed_recruit", [1], new(Hope: 2, Recruit: IncidentRecruit.CommonOrUncommon)),
                new(2, "stashed_recruit", [2], new(Recruit: IncidentRecruit.Rare)), new(3, "leave", [3])]
        }),
        new("surprise", "pic_rogue_6_34", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "unknown", [1], new(FixedCollectible: 210), HideWithCollectible: 210),
                new(12, "rogue_6_gold", [1], new(Gold: 990), ShowWithCollectible: 210)],
            [1] = [new(5, "unknown", [2, 3, 4])],
            [2] = [new(2, "population", [5], new(Hope: 20))],
            [3] = [new(3, "hpmax", [9], new(Shield: 15))],
            [4] = [new(4, "scrap_drop", [11], new(Part: IncidentPart.PreciousProcessed))],
            [5] = [new(6, "unknown", [6, 7, 10])],
            [9] = [new(9, "unknown", [6, 7, 10])],
            [11] = [new(11, "unknown", [6, 7, 10])],
            [6] = [new(7, "hpmax", [8], new(Shield: 15))],
            [7] = [new(8, "scrap_drop", [8], new(Part: IncidentPart.PreciousProcessed))],
            [10] = [new(10, "population", [8], new(Hope: 20))]
        }, MinAct: 0, MaxAct: 4, Repeatable: false, Weight: 0, IncludedInIncidentPool: false)
    ];

    private static Dictionary<int, IncidentChoice[]> DanceStages()
    {
        var leave = new IncidentChoice(8, "leave", [7]);
        // NEXT_PROB provides alternatives; without source weights use the same uniform draw as other incidents.
        return new()
        {
            [0] = [new(1, "unknown", [1, 3], LifeCost: 1), new(2, "leave", [2])],
            [1] = [new(3, "rogue_6_gold", [4], new(Gold: 40))],
            [3] = [new(4, "hpmax", [4], new(Life: 1))],
            [4] = [new(5, "unknown", [5, 6], LifeCost: 1), leave],
            [5] = [new(6, "population", [8], new(Hope: 2))],
            [6] = [new(7, "hpmax", [8], new(Life: 1))],
            [8] = [new(9, "unknown", [9, 10], LifeCost: 2), leave],
            [9] = [new(10, "scrap_drop", [11], new(Part: IncidentPart.Natural))],
            [10] = [new(11, "hpmax", [11], new(Life: 2))],
            [11] = [new(12, "unknown", [12, 13, 14], LifeCost: 2), leave],
            [12] = [new(13, "scrap_drop", [15], new(Part: IncidentPart.Processed))],
            [13] = [new(14, "rogue_6_gold", [15], new(Gold: 120))],
            [14] = [new(15, "hpmax", [15], new(Life: 2))],
            [15] = [new(16, "unknown", [16, 17], LifeCost: 2), leave],
            [16] = [new(17, "unknown", [18], new(Collectibles: 1))],
            [17] = [new(18, "hpmax", [18], new(Life: 5))],
            [18] = [new(19, "unknown", [19, 20, 21], LifeCost: 3), leave],
            [19] = [new(20, "population", [22], new(Hope: 8))],
            [20] = [new(21, "member", [22], new(HandSize: 1))],
            [21] = [new(22, "hpmax", [22], new(Life: 3))],
            [22] = [new(23, "unknown", [23], LifeCost: 3), leave],
            [23] = [new(24, "unknown", [24], new(Collectibles: 3))],
            [24] = [new(25, "unknown", [25, 26], LifeCost: 3, HideWithCollectible: 223),
                new(28, "unknown", [26], LifeCost: 3, ShowWithCollectible: 223), leave],
            [25] = [new(26, "unknown", [27], new(FixedCollectible: 223))],
            [26] = [new(27, "ap_drop", [24], new(ActionPoints: 1))]
        };
    }

    private static readonly IReadOnlyDictionary<string, IncidentDefinition> ById =
        Definitions.ToDictionary(definition => definition.Id, StringComparer.Ordinal);

    public static bool IsChoice(BlackFlowSpireMap map, BlackFlowSpireNode node) =>
        node.Content == BlackFlowSpireNodeContent.Event && !node.Completed && BlackFlowSpireResidentRules.Occupant(map, node.Id) == null;

    public static bool IsPending(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) =>
        progress.PendingNodeId == map.PositionNodeId
        && (progress.IncidentProgress?.EventId == SurpriseId || IsChoice(map, map.GetNode(map.PositionNodeId)));

    public static bool TryTriggerXiaoBajieSurprise(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, HashSet<string> seen)
    {
        if (BlackFlowSpireFloorPlan.Get(map.ActIndex).ExitContent == BlackFlowSpireNodeContent.Boss
            || seen.Contains(SurpriseId)) return false;
        var random = new StableRandom(map.Seed, map.ActIndex, $"xiaobajie-surprise/v1/{map.PositionNodeId}/{progress.StepsTaken}");
        if (random.Next(XiaoBajieSurpriseScale) >= XiaoBajieSurprisePermyriadParts) return false;
        seen.Add(SurpriseId);
        progress.PendingNodeId = map.PositionNodeId;
        progress.IncidentProgress = new(SurpriseId, 0, []);
        return true;
    }

    public static BlackFlowSpireIncidentProgress Draw(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, HashSet<string> seen)
    {
        var eligible = Definitions.Where(definition => definition.IncludedInIncidentPool
            && map.ActIndex >= definition.MinAct && map.ActIndex <= definition.MaxAct
            && (definition.GuideTarget is not { } content || map.Nodes.Any(node => IsGuideTarget(map, node, content)))
            && (definition.Repeatable || !seen.Contains(definition.Id))).ToArray();
        var pool = eligible.Where(definition => !seen.Contains(definition.Id)).ToArray();
        if (pool.Length == 0) pool = eligible;
        if (pool.Length == 0) pool = Definitions.Where(definition => definition.IncludedInIncidentPool && definition.Repeatable).ToArray();

        var random = new StableRandom(map.Seed, map.ActIndex, $"incident/v1/{map.PositionNodeId}/{progress.StepsTaken}");
        var totalWeight = pool.Sum(definition => definition.Weight);
        var roll = random.Next(totalWeight);
        var chosen = pool[^1];
        foreach (var candidate in pool)
        {
            if (roll < candidate.Weight)
            {
                chosen = candidate;
                break;
            }
            roll -= candidate.Weight;
        }
        seen.Add(chosen.Id);
        return new(chosen.Id, 0, []);
    }

    public static IncidentDefinition Get(string id) => ById[id];

    public static IncidentChoice[] Options(BlackFlowSpireIncidentProgress incident, BlackFlowSpireNode? destination,
        BlackFlowSpireCollectibleInventory collectibles)
    {
        var choices = Get(incident.EventId).Stages.GetValueOrDefault(incident.Stage) ?? [];
        return choices.Where(choice => (destination != null || choice.Destination == IncidentDestination.None)
            && (choice.ShowWithCollectible == 0 || collectibles.Has(choice.ShowWithCollectible))
            && (choice.HideWithCollectible == 0 || !collectibles.Has(choice.HideWithCollectible))).ToArray();
    }

    public static bool CanChoose(BlackFlowSpireMap map, IncidentChoice choice, int gold, int life,
        BlackFlowSpireEngineInventory engine, BlackFlowSpireNode? destination, int actionPoints) =>
        gold >= choice.GoldCost && (!choice.HalfLife || life > 1) && (choice.LifeCost == 0 || life > choice.LifeCost)
        && actionPoints >= choice.ActionPointCost && engine.Parts.Count >= choice.ProcessedPartCost
        && (choice.CollectibleCost == 0 || engine.Collectibles.Has(choice.CollectibleCost))
        && (!choice.RequiresCageController || engine.NaturalParts.Any(part => part.Kind == BlackFlowSpireNaturalPartKind.CageController))
        && (choice.GoldCost == 0 || choice.Reward.Collectibles == 0 || CollectiblePool(engine).Count >= choice.Reward.Collectibles)
        && (choice.Destination != IncidentDestination.Enter
            || destination != null && BlackFlowSpireResidentRules.CanEnter(map, destination));

    public static List<BlackFlowSpireCollectible> CollectiblePool(BlackFlowSpireEngineInventory engine) =>
        BlackFlowSpireCollectibleCatalog.All.Where(item => BlackFlowSpireCollectibleRules.CanRollRandomReward(item)
            && !engine.Collectibles.Has(item.Number)).OrderBy(item => item.Number).ToList();

    public static BlackFlowSpireNode? FindDestination(BlackFlowSpireMap map, BlackFlowSpireIncidentProgress incident)
    {
        var definition = Get(incident.EventId);
        if (definition.GuideTarget is not { } content || !definition.Stages.TryGetValue(incident.Stage, out var choices)
            || !choices.Any(choice => choice.Destination != IncidentDestination.None)) return null;
        return BlackFlowSpireFog.GetNodesInRange(map, map.PositionNodeId, map.Nodes.Count)
            .OrderBy(reachable => reachable.Steps).ThenBy(reachable => reachable.NodeId)
            .Select(reachable => map.GetNode(reachable.NodeId))
            .FirstOrDefault(node => IsGuideTarget(map, node, content));
    }

    private static bool IsGuideTarget(BlackFlowSpireMap map, BlackFlowSpireNode node, BlackFlowSpireNodeContent content) =>
        content == BlackFlowSpireNodeContent.Employ ? BlackFlowSpireEmployRules.IsChoice(map, node)
            : node.Content == content && !node.Completed;

    public static void Complete(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        var node = map.GetNode(map.PositionNodeId);
        var completedNow = node.Content == BlackFlowSpireNodeContent.Event && !node.Completed;
        if (node.Content == BlackFlowSpireNodeContent.Event)
            BlackFlowSpireNodeLifecycle.MakeEmpty(node, createdByCompletion: true);
        progress.PendingNodeId = null;
        progress.IncidentProgress = null;
        if (completedNow) BlackFlowSpireTravelRules.NotifyNodeCompleted(map, progress, node.Id);
    }
}
