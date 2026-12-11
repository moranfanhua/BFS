namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class BoardVinePart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.BoardVine;
    public override string IconId => "rogue_6_scrap_G_09";
    public override int BaseAppraisal => 8;

    public override void OnOtherPartObtained(BlackFlowSpireNaturalPart self) => self.Adjust(4);
}
