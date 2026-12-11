using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class CannotExpressPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.CannotExpress;
    public override string IconId => "rogue_6_scrap_M_16";
    public override int? PurchaseOriginium => 16;
    public override int Uses => 1;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.Anywhere;
    public override BlackFlowSpirePartDestination Destination => BlackFlowSpirePartDestination.Incident;
    public override bool ConvertsIncidentToShop => true;

    public override void OnArrived(BlackFlowSpireMap map, BlackFlowSpireNode target)
    {
        target.Kind = BlackFlowSpireNodeKind.Event;
        target.Content = BlackFlowSpireNodeContent.Shop;
        target.Details = null;
        target.CombatSetup = null;
        target.Completed = false;
    }
}
