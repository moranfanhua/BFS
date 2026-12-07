// 囊中骨

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible204Behavior : BlackFlowSpireCollectibleBehavior
{
    private static readonly BlackFlowSpireProcessedPartKind[] OrdinaryParts =
    [
        BlackFlowSpireProcessedPartKind.ScrapWheel,
        BlackFlowSpireProcessedPartKind.ScrapProsthetic,
        BlackFlowSpireProcessedPartKind.StandardEngine,
        BlackFlowSpireProcessedPartKind.AirCushionBase,
        BlackFlowSpireProcessedPartKind.PrototypeExoskeleton,
        BlackFlowSpireProcessedPartKind.XiaoBajie,
        BlackFlowSpireProcessedPartKind.Horn
    ];

    public override int Number => 204;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random)
    {
        for (var i = 0; i < 3; i++) inventory.Add(OrdinaryParts[random.Next(OrdinaryParts.Length)]);
        return default;
    }
}
