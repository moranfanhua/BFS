using System.Text.Json.Serialization;

namespace BlackFlowSpire.Parts;

[JsonConverter(typeof(JsonStringEnumConverter<BlackFlowSpireNaturalPartKind>))]
public enum BlackFlowSpireNaturalPartKind
{
    Seed, BloodMushroom, FogTumbleweed, EchoCorn, Wave, FrostCrystalTree, GrowingMoss, DriedMossBall,
    BoardVine, HomesickFruit, BrilliantTruffle, CageController, ThinBurialGrass, LifeAndDeath,
    BloodOrange, TravelFluff, LoveGrass, UnfatedFruit, SeedPod
}

public sealed record BlackFlowSpireNaturalPartDefinition(BlackFlowSpireNaturalPartKind Kind, int BaseAppraisal);

public static class BlackFlowSpireNaturalParts
{
    public static IReadOnlyList<BlackFlowSpireNaturalPartDefinition> All { get; } =
        Array.AsReadOnly(BlackFlowSpirePartRegistry.AllNatural.Select(behavior => behavior.ToDefinition()).ToArray());

    public static BlackFlowSpireNaturalPartDefinition Get(BlackFlowSpireNaturalPartKind kind) =>
        BlackFlowSpirePartRegistry.Get(kind).ToDefinition();
}

public sealed class BlackFlowSpireNaturalPart
{
    public int Id { get; set; }
    public BlackFlowSpireNaturalPartKind Kind { get; set; }
    public int Appraisal { get; set; }
    public void Adjust(int amount) => Appraisal = (int)Math.Clamp((long)Appraisal + amount, 0, int.MaxValue);
}
