using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;

namespace BlackFlowSpire.Parts;

public static class BlackFlowSpireConceptRules
{
    public static BlackFlowSpireConceptEffects OnProcessedArrival(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNode node)
    {
        // Read the original node, not its fog icon or the roaming-resident overlay.
        var combat = node.Kind is BlackFlowSpireNodeKind.Combat or BlackFlowSpireNodeKind.Boss;
        var visualId = node.Details?.VisualId ?? node.Content switch
        {
            BlackFlowSpireNodeContent.Reward => BlackFlowSpireNodeVisuals.WISH,
            BlackFlowSpireNodeContent.Light => BlackFlowSpireNodeVisuals.LIGHT,
            BlackFlowSpireNodeContent.Rest => BlackFlowSpireNodeVisuals.REST,
            BlackFlowSpireNodeContent.Sacrifice => BlackFlowSpireNodeVisuals.SACRIFICE,
            BlackFlowSpireNodeContent.Employ => BlackFlowSpireNodeVisuals.EMPLOY,
            _ => null
        };
        return Activate(inventory, behavior => behavior.MatchesArrival(combat, visualId));
    }

    public static BlackFlowSpireConceptEffects OnNaturalSold(BlackFlowSpireEngineInventory inventory, int appraisal) =>
        Activate(inventory, behavior => behavior.MatchesNaturalSale(appraisal));

    private static BlackFlowSpireConceptEffects Activate(BlackFlowSpireEngineInventory inventory,
        Func<BlackFlowSpireConceptPartBehavior, bool> matches)
    {
        var effects = new BlackFlowSpireConceptEffects();
        foreach (var part in inventory.ConceptParts.ToArray())
        {
            var behavior = BlackFlowSpirePartRegistry.Get(part.Kind);
            if (part.RemainingActivations == 0 || !matches(behavior)) continue;
            behavior.ApplyEffects(effects);
            if (part.RemainingActivations.HasValue && --part.RemainingActivations == 0) inventory.DiscardConcept(part.Id);
        }
        return effects;
    }
}
