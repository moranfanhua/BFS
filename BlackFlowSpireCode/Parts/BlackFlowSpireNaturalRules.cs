using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Parts;

public static class BlackFlowSpireNaturalRules
{
    public static void PartObtained(IEnumerable<BlackFlowSpireNaturalPart> existingParts)
    {
        foreach (var part in existingParts)
            BlackFlowSpirePartRegistry.Get(part.Kind).OnOtherPartObtained(part);
    }

    public static void NodesRevealed(BlackFlowSpireEngineInventory inventory, int count)
    {
        foreach (var part in inventory.NaturalParts)
            BlackFlowSpirePartRegistry.Get(part.Kind).OnNodesRevealed(part, count);
    }

    public static void DistanceMoved(BlackFlowSpireEngineInventory inventory, int distance)
    {
        foreach (var part in inventory.NaturalParts)
            BlackFlowSpirePartRegistry.Get(part.Kind).OnDistanceMoved(part, distance);
    }

    public static IReadOnlyList<int> JourneyFinished(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory)
    {
        inventory.NaturalMovementCount++;
        foreach (var part in inventory.NaturalParts)
            BlackFlowSpirePartRegistry.Get(part.Kind).OnJourneyFinished(map, inventory, part);
        NodeEntered(map, inventory, map.GetNode(map.PositionNodeId));
        return inventory.NaturalParts.Where(part => BlackFlowSpirePartRegistry.Get(part.Kind).MovementPaymentOriginium > 0)
            .Select(part => part.Id).ToArray();
    }

    public static void NodeEntered(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory, BlackFlowSpireNode node)
    {
        var combat = node.Kind is BlackFlowSpireNodeKind.Combat or BlackFlowSpireNodeKind.Boss
            || map.RoamingResidents.Any(resident => resident.NodeId == node.Id);
        foreach (var part in inventory.NaturalParts)
            BlackFlowSpirePartRegistry.Get(part.Kind).OnNodeEntered(map, node, combat, part);
    }

    public static void CardObtained(BlackFlowSpireEngineInventory inventory)
    {
        foreach (var part in inventory.NaturalParts)
            BlackFlowSpirePartRegistry.Get(part.Kind).OnCardObtained(part);
    }

    public static void CombatFinished(BlackFlowSpireEngineInventory inventory, int targetLifeLost)
    {
        foreach (var part in inventory.NaturalParts.ToArray())
            BlackFlowSpirePartRegistry.Get(part.Kind).OnCombatFinished(inventory, part, targetLifeLost);
    }
}
