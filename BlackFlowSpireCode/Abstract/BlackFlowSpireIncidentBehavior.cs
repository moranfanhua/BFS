using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Incidents;

public abstract class BlackFlowSpireIncidentBehavior
{
    public abstract string Id { get; }
    public abstract int Order { get; }
    public abstract string Background { get; }
    public virtual int MinAct => 0;
    public virtual int MaxAct => 4;
    public virtual bool Repeatable => true;
    public virtual int Weight => 100;
    public virtual BlackFlowSpireNodeContent? GuideTarget => null;
    public virtual bool IncludedInIncidentPool => true;

    // Stage 0 denotes scene_ro6_*_enter. Choice and stage numbers follow the source table.
    // A stage with no choices displays the shared result button. An empty NextStages array completes the incident.
    public abstract IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; }

    public virtual bool IsEligible(BlackFlowSpireMap map, IReadOnlySet<string> seen) =>
        IncludedInIncidentPool
        && map.ActIndex >= MinAct && map.ActIndex <= MaxAct
        && (GuideTarget is not { } content || map.Nodes.Any(node => IsGuideTarget(map, node, content)))
        && (Repeatable || !seen.Contains(Id));

    public virtual IncidentChoice[] GetOptions(BlackFlowSpireIncidentProgress incident, BlackFlowSpireNode? destination,
        BlackFlowSpireCollectibleInventory collectibles)
    {
        var choices = Stages.GetValueOrDefault(incident.Stage) ?? [];
        return choices.Where(choice => (destination != null || choice.Destination == IncidentDestination.None)
            && (choice.ShowWithCollectible == 0 || collectibles.Has(choice.ShowWithCollectible))
            && (choice.HideWithCollectible == 0 || !collectibles.Has(choice.HideWithCollectible))).ToArray();
    }

    public virtual bool CanChoose(BlackFlowSpireMap map, IncidentChoice choice, int gold, int life,
        BlackFlowSpireEngineInventory engine, BlackFlowSpireNode? destination, int actionPoints) =>
        gold >= choice.GoldCost && (!choice.HalfLife || life > 1) && (choice.LifeCost == 0 || life > choice.LifeCost)
        && actionPoints >= choice.ActionPointCost && engine.Parts.Count >= choice.ProcessedPartCost
        && (choice.CollectibleCost == 0 || engine.Collectibles.Has(choice.CollectibleCost))
        && (!choice.RequiresCageController || engine.NaturalParts.Any(part => part.Kind == BlackFlowSpireNaturalPartKind.CageController))
        && (choice.GoldCost == 0 || choice.Reward.Collectibles == 0
            || BlackFlowSpireIncidentRules.CollectiblePool(engine).Count >= choice.Reward.Collectibles)
        && (choice.Destination != IncidentDestination.Enter
            || destination != null && BlackFlowSpireResidentRules.CanEnter(map, destination));

    public virtual BlackFlowSpireNode? FindDestination(BlackFlowSpireMap map, BlackFlowSpireIncidentProgress incident)
    {
        if (GuideTarget is not { } content || !Stages.TryGetValue(incident.Stage, out var choices)
            || !choices.Any(choice => choice.Destination != IncidentDestination.None)) return null;
        return BlackFlowSpireFog.GetNodesInRange(map, map.PositionNodeId, map.Nodes.Count)
            .OrderBy(reachable => reachable.Steps).ThenBy(reachable => reachable.NodeId)
            .Select(reachable => map.GetNode(reachable.NodeId))
            .FirstOrDefault(node => IsGuideTarget(map, node, content));
    }

    public IncidentDefinition ToDefinition() =>
        new(Id, Background, Stages, MinAct, MaxAct, Repeatable, Weight, GuideTarget, IncludedInIncidentPool);

    private static bool IsGuideTarget(BlackFlowSpireMap map, BlackFlowSpireNode node, BlackFlowSpireNodeContent content) =>
        content == BlackFlowSpireNodeContent.Employ ? BlackFlowSpireEmployRules.IsChoice(map, node)
            : node.Content == content && !node.Completed;
}
