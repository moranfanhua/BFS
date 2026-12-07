// 襁褓骏鹰

using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible033Behavior : BlackFlowSpireCollectibleBehavior
{
    public override int Number => 33;
    public override bool IsSpecialSource => true;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => new(Hope: 1);

    public override bool RevealsEntireMap(BlackFlowSpireMap map) => map.ActIndex < 2;

    public override bool RevealMap(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory, bool countInformation) =>
        RevealsEntireMap(map) && BlackFlowSpireFog.RevealAll(map, countInformation ? inventory : null).Count > 0;
}
