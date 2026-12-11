using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Incidents;

public static class BlackFlowSpireIncidentRules
{
    public const int Leave = 0;
    public const string SurpriseId = "surprise";
    public const int XiaoBajieSurprisePermyriadParts = 325;
    public const int XiaoBajieSurpriseScale = 100_000;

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
        var behaviors = BlackFlowSpireIncidentRegistry.All;
        var eligible = behaviors.Where(behavior => behavior.IsEligible(map, seen)).ToArray();
        var pool = eligible.Where(behavior => !seen.Contains(behavior.Id)).ToArray();
        if (pool.Length == 0) pool = eligible;
        if (pool.Length == 0) pool = behaviors.Where(behavior => behavior.IncludedInIncidentPool && behavior.Repeatable).ToArray();

        var random = new StableRandom(map.Seed, map.ActIndex, $"incident/v1/{map.PositionNodeId}/{progress.StepsTaken}");
        var totalWeight = pool.Sum(behavior => behavior.Weight);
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

    public static IncidentDefinition Get(string id) => BlackFlowSpireIncidentRegistry.Get(id).ToDefinition();

    public static IncidentChoice[] Options(BlackFlowSpireIncidentProgress incident, BlackFlowSpireNode? destination,
        BlackFlowSpireCollectibleInventory collectibles) =>
        BlackFlowSpireIncidentRegistry.Get(incident.EventId).GetOptions(incident, destination, collectibles);

    public static bool CanChoose(BlackFlowSpireMap map, BlackFlowSpireIncidentProgress incident, IncidentChoice choice,
        int gold, int life, BlackFlowSpireEngineInventory engine, BlackFlowSpireNode? destination, int actionPoints) =>
        BlackFlowSpireIncidentRegistry.Get(incident.EventId).CanChoose(map, choice, gold, life, engine, destination, actionPoints);

    public static List<BlackFlowSpireCollectible> CollectiblePool(BlackFlowSpireEngineInventory engine) =>
        BlackFlowSpireCollectibleCatalog.All.Where(item => BlackFlowSpireCollectibleRules.CanRollRandomReward(item)
            && !engine.Collectibles.Has(item.Number)).OrderBy(item => item.Number).ToList();

    public static BlackFlowSpireNode? FindDestination(BlackFlowSpireMap map, BlackFlowSpireIncidentProgress incident) =>
        BlackFlowSpireIncidentRegistry.Get(incident.EventId).FindDestination(map, incident);

    internal static BlackFlowSpireMoveResult EnterDestination(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireNode destination, BlackFlowSpireEngineInventory engine)
    {
        var distance = map.FindShortestPath(map.PositionNodeId, destination.Id).Count - 1;
        map.PositionNodeId = destination.Id;
        destination.Visited = true;
        progress.PendingNodeId = destination.Id;
        progress.StepsTaken++;
        BlackFlowSpireNaturalRules.DistanceMoved(engine, distance);
        BlackFlowSpireFog.RevealNearby(map, engine);
        BlackFlowSpireTopiaRules.RecordAffectedNodeTransit(map, destination.Id, progress);
        BlackFlowSpireResidentRules.AdvanceAfterMove(map);
        return new(destination.Id, BlackFlowSpireTravelRules.RequiresRoom(destination, map), progress.ActionPointsRemaining)
        {
            NaturalPaymentIds = BlackFlowSpireNaturalRules.JourneyFinished(map, engine)
        };
    }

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
