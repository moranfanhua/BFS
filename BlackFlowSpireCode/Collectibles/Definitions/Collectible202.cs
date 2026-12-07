// 复得之轮

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible202Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 202;

    public override void OnProcessedPartExhausted(BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map,
        BlackFlowSpireProcessedPart part, int stepsTaken)
    {
        var random = new StableRandom(map.Seed, map.ActIndex, $"recovered-part/{part.Id}/{stepsTaken}");
        inventory.Add(BlackFlowSpireProcessedParts.All[random.Next(BlackFlowSpireProcessedParts.All.Count)].Kind);
    }
}
