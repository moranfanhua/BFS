// 林中小手

using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles.Definitions;

internal sealed class Collectible205Behavior : BlackFlowSpireCollectibleBehavior
{
    private static readonly BlackFlowSpireNaturalPartKind[] OrdinaryParts =
    [
        BlackFlowSpireNaturalPartKind.Seed,
        BlackFlowSpireNaturalPartKind.BloodMushroom,
        BlackFlowSpireNaturalPartKind.FogTumbleweed,
        BlackFlowSpireNaturalPartKind.Wave,
        BlackFlowSpireNaturalPartKind.DriedMossBall,
        BlackFlowSpireNaturalPartKind.ThinBurialGrass,
        BlackFlowSpireNaturalPartKind.BloodOrange,
        BlackFlowSpireNaturalPartKind.SeedPod
    ];

    public override int Number => 205;

    public override BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random)
    {
        for (var i = 0; i < 3; i++) inventory.AddNatural(OrdinaryParts[random.Next(OrdinaryParts.Length)]);
        return default;
    }
}
