namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class TravelFluffPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.TravelFluff;
    public override string IconId => "rogue_6_scrap_G_16";
    public override int BaseAppraisal => 1;

    public override void OnDistanceMoved(BlackFlowSpireNaturalPart self, int distance) => self.Adjust(distance);
}
