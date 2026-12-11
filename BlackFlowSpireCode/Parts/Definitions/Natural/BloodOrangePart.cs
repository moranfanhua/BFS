using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class BloodOrangePart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.BloodOrange;
    public override string IconId => "rogue_6_scrap_G_15";
    public override int? PurchaseOriginium => 4;
    public override int BaseAppraisal => 2;

    public override void OnNodeEntered(BlackFlowSpireMap map, BlackFlowSpireNode node, bool isCombat, BlackFlowSpireNaturalPart self)
    {
        if (!isCombat) self.Adjust(2);
    }
}
