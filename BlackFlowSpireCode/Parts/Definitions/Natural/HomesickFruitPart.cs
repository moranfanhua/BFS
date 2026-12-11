using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class HomesickFruitPart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.HomesickFruit;
    public override string IconId => "rogue_6_scrap_G_10";
    public override int BaseAppraisal => 32;

    public override void OnJourneyFinished(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self) =>
        self.Adjust(-2);
}
