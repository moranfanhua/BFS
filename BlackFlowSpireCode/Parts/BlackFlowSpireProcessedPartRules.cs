using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Parts;

public static class BlackFlowSpireProcessedPartRules
{
    public static IReadOnlyDictionary<int, BlackFlowSpireTravelRoute> FindRoutes(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory) =>
        inventory.LoadedPart is { } part && !inventory.IsOverloaded
            ? FindRoutes(map, part, BlackFlowSpireCollectibleRules.MakesLastPartUseFree(inventory.Collectibles))
            : new Dictionary<int, BlackFlowSpireTravelRoute>();

    internal static IReadOnlyDictionary<int, BlackFlowSpireTravelRoute> FindRoutes(BlackFlowSpireMap map, BlackFlowSpireProcessedPart part, bool freeLastUse)
    {
        var behavior = BlackFlowSpirePartRegistry.Get(part.Kind);
        // Random destinations are chosen at confirmation, never by hovering a map node.
        return behavior.RandomDestination ? new Dictionary<int, BlackFlowSpireTravelRoute>()
            : EligibleTargets(map, behavior).ToDictionary(node => node.Id, node => Route(map, part, behavior, node.Id, freeLastUse));
    }

    public static int RandomTarget(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, BlackFlowSpireEngineInventory inventory)
    {
        var part = inventory.LoadedPart ?? throw new InvalidOperationException("No part is loaded.");
        var behavior = BlackFlowSpirePartRegistry.Get(part.Kind);
        if (!behavior.RandomDestination) throw new InvalidOperationException("This part does not choose a random destination.");
        var choices = EligibleTargets(map, behavior).OrderBy(node => node.Id).ToArray();
        if (choices.Length == 0) throw new InvalidOperationException("No valid random destination exists.");
        // A preview never advances RNG; confirmation and validation choose the same
        // destination, and a reload cannot reroll an already committed movement.
        var random = new StableRandom(map.Seed, map.ActIndex, $"processed-parts/{part.Id}/{part.RemainingUses}/{progress.StepsTaken}");
        return choices[random.Next(choices.Length)].Id;
    }

    public static BlackFlowSpireTravelRoute PlanMove(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory inventory, int targetId)
    {
        if (inventory.IsOverloaded) throw new InvalidOperationException("The parts inventory is overloaded.");
        var part = inventory.LoadedPart ?? throw new InvalidOperationException("No part is loaded.");
        var behavior = BlackFlowSpirePartRegistry.Get(part.Kind);
        if (!EligibleTargets(map, behavior).Any(node => node.Id == targetId)
            || behavior.RandomDestination && RandomTarget(map, progress, inventory) != targetId)
            throw new ArgumentException("The destination is not valid for the loaded part.", nameof(targetId));
        if (!BlackFlowSpireResidentRules.CanEnter(map, map.GetNode(targetId)))
            throw new InvalidOperationException("This dedicated special encounter has not been configured yet.");
        var route = Route(map, part, behavior, targetId, BlackFlowSpireCollectibleRules.MakesLastPartUseFree(inventory.Collectibles));
        if (progress.ActionPointsRemaining < route.ActionPointCost)
            throw new InvalidOperationException("Not enough exploration action points.");
        return route;
    }

    public static BlackFlowSpireMoveResult Move(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireTravelRoute route)
    {
        var part = inventory.LoadedPart ?? throw new InvalidOperationException("No part is loaded.");
        if (route.ProcessedPartId != part.Id) throw new InvalidOperationException("The loaded part changed.");
        var behavior = BlackFlowSpirePartRegistry.Get(part.Kind);
        var target = map.GetNode(route.NodeIds[^1]);
        var source = map.GetNode(map.PositionNodeId);
        var distance = Math.Abs(source.X - target.X) + Math.Abs(source.Y - target.Y);
        // The jump never visits, completes or consumes intervening nodes.
        BlackFlowSpireNodeLifecycle.Leave(map.GetNode(map.PositionNodeId));
        map.PositionNodeId = target.Id;
        target.Visited = true;
        progress.StepsTaken++;
        progress.ActionPointsRemaining += behavior.ActionPointGain
            - Cost(part, behavior, BlackFlowSpireCollectibleRules.MakesLastPartUseFree(inventory.Collectibles));
        inventory.ConsumeLoadedPart();
        if (part.RemainingUses == 0)
            BlackFlowSpireCollectibleRules.OnProcessedPartExhausted(inventory, map, part, progress.StepsTaken);
        behavior.OnArrived(map, target);
        target.Revealed = true;
        BlackFlowSpireNaturalRules.DistanceMoved(inventory, distance);
        BlackFlowSpireFog.RevealNearby(map, inventory);
        BlackFlowSpireTopiaRules.RecordAffectedNodeTransit(map, target.Id, progress);
        BlackFlowSpireVantageRules.OnArrival(map, progress, target.Id, inventory);
        var requiresRoom = BlackFlowSpireTravelRules.RequiresRoom(target, map);
        var pending = BlackFlowSpireTravelRules.RequiresSettlement(map, target, requiresRoom);
        progress.PendingNodeId = pending ? target.Id : null;
        if (pending) target.Completed = false;
        else BlackFlowSpireTravelRules.CompleteArrival(map, progress, target);
        var conceptEffects = BlackFlowSpireConceptRules.OnProcessedArrival(inventory, target);
        if (conceptEffects.RevealAll) BlackFlowSpireFog.RevealFrom(map, target.Id, map.Nodes.Count, inventory);
        BlackFlowSpireTopiaRules.RefreshUnvisitedNodes(map, progress);
        if (!BlackFlowSpirePassageRules.IsPending(map, progress)) BlackFlowSpireResidentRules.AdvanceAfterMove(map);
        return new(target.Id, requiresRoom, progress.ActionPointsRemaining)
        {
            HopeGain = behavior.HopeGain, OriginiumGain = behavior.OriginiumGain,
            NaturalPaymentIds = BlackFlowSpireNaturalRules.JourneyFinished(map, inventory), ConceptEffects = conceptEffects
        };
    }

    private static int Cost(BlackFlowSpireProcessedPart part, BlackFlowSpireProcessedPartBehavior behavior, bool freeLastUse) =>
        freeLastUse && part.RemainingUses == 1 ? 0 : behavior.ActionPointCost;

    private static BlackFlowSpireTravelRoute Route(BlackFlowSpireMap map, BlackFlowSpireProcessedPart part,
        BlackFlowSpireProcessedPartBehavior behavior, int targetId, bool freeLastUse) =>
        new([map.PositionNodeId, targetId], Cost(part, behavior, freeLastUse))
    {
        ProcessedPartId = part.Id, ArrivalActionPointGain = behavior.ActionPointGain
    };

    private static IEnumerable<BlackFlowSpireNode> EligibleTargets(BlackFlowSpireMap map, BlackFlowSpireProcessedPartBehavior behavior)
    {
        var source = map.GetNode(map.PositionNodeId);
        foreach (var node in map.Nodes)
        {
            if (node.Id == source.Id) continue;
            var inRange = map.IgnoreMovementRange || behavior.IsTargetInRange(source, node);
            if (!inRange || behavior.RequiresObservedTarget && BlackFlowSpireNodePresentation.Get(node, map: map).IsMasked) continue;
            var combat = node.Kind is BlackFlowSpireNodeKind.Combat or BlackFlowSpireNodeKind.Boss
                || BlackFlowSpireResidentRules.Occupant(map, node.Id) != null;
            if (behavior.MatchesDestination(map, node, combat)) yield return node;
        }
    }
}
