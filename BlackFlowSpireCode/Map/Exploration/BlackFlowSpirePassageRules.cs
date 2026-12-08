using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Map.Exploration;

public static class BlackFlowSpirePassageRules
{
    public static bool IsPending(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) =>
        progress.PendingNodeId == map.PositionNodeId
        && map.GetNode(map.PositionNodeId).Content == BlackFlowSpireNodeContent.Door;

    public static BlackFlowSpireMoveResult Resolve(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, bool usePassage,
        BlackFlowSpireEngineInventory? inventory = null)
    {
        BlackFlowSpireMapValidator.Validate(map);
        if (progress.HuntPhase != BlackFlowSpireHuntPhase.None || !IsPending(map, progress))
            throw new InvalidOperationException("No passage choice is pending at the current location.");
        var source = map.GetNode(map.PositionNodeId);
        var destination = map.GetNode(source.PairedNodeId!.Value);
        progress.PendingNodeId = null;
        BlackFlowSpireTravelRules.CompleteArrival(map, progress, source);
        if (usePassage)
        {
            map.PositionNodeId = destination.Id;
            destination.Visited = true;
            // Record a positional transition for native floor history, without paying AP.
            progress.StepsTaken++;
            BlackFlowSpireFog.RevealNearby(map, inventory);
            if (inventory != null) BlackFlowSpireNaturalRules.NodeEntered(map, inventory, destination);
            BlackFlowSpireTopiaRules.RecordAffectedNodeTransit(map, destination.Id, progress);
            BlackFlowSpireTravelRules.CompleteArrival(map, progress, destination);
            BlackFlowSpireTopiaRules.RefreshUnvisitedNodes(map, progress);
        }
        BlackFlowSpireResidentRules.AdvanceAfterMove(map);
        // Arrival never prompts again: this resolves the pair once, without a teleport loop.
        return new(map.PositionNodeId, false, progress.ActionPointsRemaining);
    }
}
