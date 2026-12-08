namespace BlackFlowSpire.Parts.Definitions.Processed;

internal sealed class ForceFeedbackSteeringWheelPart : BlackFlowSpireProcessedPartBehavior
{
    public override BlackFlowSpireProcessedPartKind Kind => BlackFlowSpireProcessedPartKind.ForceFeedbackSteeringWheel;
    public override string IconId => "rogue_6_scrap_M_14";
    public override int? PurchaseOriginium => 12;
    public override int Uses => 2;
    public override BlackFlowSpirePartRange Range => BlackFlowSpirePartRange.SameRowOrColumn;
}
