using BlackFlowSpire.Map.Collectibles;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Map.Exploration;

public sealed record BlackFlowSpireIncidentProgress(string EventId, int Stage, int[] SelectedChoices);

internal enum IncidentPart { None, Processed, Concept, Natural, CageController, PreciousProcessed }
internal enum IncidentRecruit { None, CommonOrUncommon, Rare }
internal enum IncidentDestination { None, RevealStronghold, EnterStronghold }

internal readonly record struct IncidentReward(int Hope = 0, int Gold = 0, int MaxLife = 0, int Shield = 0,
    int ActionPoints = 0, IncidentPart Part = IncidentPart.None, int Collectibles = 0, int FixedCollectible = 0,
    IncidentRecruit Recruit = IncidentRecruit.None);

internal sealed record IncidentChoice(int Id, string Icon, int[] NextStages, IncidentReward Reward = default,
    int GoldCost = 0, int LifeCost = 0, bool HalfLife = false, IncidentDestination Destination = IncidentDestination.None)
{
    public int TargetLifeCost(int current) => HalfLife ? current / 2 : LifeCost;
}

internal sealed record IncidentDefinition(string Id, string Background, IReadOnlyDictionary<int, IncidentChoice[]> Stages,
    int MinAct = 0, int MaxAct = 4, bool Repeatable = true, int Weight = 100, bool RequiresStronghold = false,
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
            [1] = [new(3, "unknown", [], Destination: IncidentDestination.EnterStronghold),
                new(4, "unknown", [], Destination: IncidentDestination.RevealStronghold)]
        }, MinAct: 0, MaxAct: 4, Repeatable: false, RequiresStronghold: true),
        new("hire1", "pic_rogue_6_19", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(1, "stashed_recruit", [1], new(Hope: 2, Recruit: IncidentRecruit.CommonOrUncommon)),
                new(2, "stashed_recruit", [2], new(Recruit: IncidentRecruit.Rare)), new(3, "leave", [3])]
        }),
        new("surprise", "pic_rogue_6_34", new Dictionary<int, IncidentChoice[]>
        {
            [0] = [new(12, "rogue_6_gold", [1], new(Gold: 990))],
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
        var hasStronghold = map.Nodes.Any(node => node.Content == BlackFlowSpireNodeContent.BattleSavage && !node.Completed);
        var eligible = Definitions.Where(definition => definition.IncludedInIncidentPool
            && map.ActIndex >= definition.MinAct && map.ActIndex <= definition.MaxAct
            && (!definition.RequiresStronghold || hasStronghold)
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

    public static IncidentChoice[] Options(BlackFlowSpireIncidentProgress incident, BlackFlowSpireNode? stronghold)
    {
        var choices = Get(incident.EventId).Stages.GetValueOrDefault(incident.Stage) ?? [];
        return stronghold != null ? choices : choices.Where(choice => choice.Destination == IncidentDestination.None).ToArray();
    }

    public static bool CanChoose(BlackFlowSpireMap map, IncidentChoice choice, int gold, int life,
        BlackFlowSpireEngineInventory engine, BlackFlowSpireNode? stronghold) =>
        gold >= choice.GoldCost && (!choice.HalfLife || life > 1) && (choice.LifeCost == 0 || life > choice.LifeCost)
        && (choice.Reward.Collectibles == 0 || CollectiblePool(engine).Count >= choice.Reward.Collectibles)
        && (choice.Destination != IncidentDestination.EnterStronghold
            || stronghold != null && BlackFlowSpireResidentRules.CanEnter(map, stronghold));

    public static List<BlackFlowSpireCollectible> CollectiblePool(BlackFlowSpireEngineInventory engine) =>
        BlackFlowSpireCollectibleCatalog.All.Where(item => BlackFlowSpireCollectibleRules.CanRollRandomReward(item)
            && !engine.Collectibles.Has(item.Number)).OrderBy(item => item.Number).ToList();

    public static BlackFlowSpireNode? FindStronghold(BlackFlowSpireMap map, BlackFlowSpireIncidentProgress incident)
    {
        if (!OptionsRequireStronghold(incident)) return null;
        return BlackFlowSpireFog.GetNodesInRange(map, map.PositionNodeId, map.Nodes.Count)
            .OrderBy(reachable => reachable.Steps).ThenBy(reachable => reachable.NodeId)
            .Select(reachable => map.GetNode(reachable.NodeId))
            .FirstOrDefault(node => node.Content == BlackFlowSpireNodeContent.BattleSavage && !node.Completed);
    }

    private static bool OptionsRequireStronghold(BlackFlowSpireIncidentProgress incident) =>
        Get(incident.EventId).Stages.TryGetValue(incident.Stage, out var choices)
        && choices.Any(choice => choice.Destination != IncidentDestination.None);

    public static void Complete(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        var node = map.GetNode(map.PositionNodeId);
        if (node.Content == BlackFlowSpireNodeContent.Event)
            BlackFlowSpireNodeLifecycle.MakeEmpty(node, createdByCompletion: true);
        progress.PendingNodeId = null;
        progress.IncidentProgress = null;
    }
}
