using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Parts.Definitions.Natural;

internal sealed class WavePart : BlackFlowSpireNaturalPartBehavior
{
    public override BlackFlowSpireNaturalPartKind Kind => BlackFlowSpireNaturalPartKind.Wave;
    public override string IconId => "rogue_6_scrap_G_05";
    public override int? PurchaseOriginium => 6;
    public override int BaseAppraisal => 3;

    public override void OnJourneyFinished(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self)
    {
        var random = new StableRandom(map.Seed, map.ActIndex, $"natural-wave/{inventory.NaturalMovementCount}/{self.Id}");
        self.Appraisal = (int)Math.Clamp((long)self.Appraisal + (random.Next(2) == 0 ? -6 : 8), 0, 999);
    }
}
