using System.Text.Json.Serialization;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Parts;

[JsonConverter(typeof(JsonStringEnumConverter<BlackFlowSpireProcessedPartKind>))]
public enum BlackFlowSpireProcessedPartKind
{
    ScrapWheel, ScrapProsthetic, StandardEngine, HeavySpring, AirCushionBase, PrototypeExoskeleton,
    XiaoBajie, DisposableJetpack, MotherSnowmelt, CannotsTentacle, StructuralPrinciple, SimpleRemote,
    EmergencyEjectionSeat, ForceFeedbackSteeringWheel, Horn, CannotExpress
}

public enum BlackFlowSpirePartRange { Straight, AdjacentEight, DiamondTwo, Anywhere, SameRowOrColumn }
public enum BlackFlowSpirePartDestination { Any, NonCombat, Trader, Exit, Combat, Incident }

public sealed record BlackFlowSpireProcessedPartDefinition(BlackFlowSpireProcessedPartKind Kind,
    int Uses, BlackFlowSpirePartRange Range, BlackFlowSpirePartDestination Destination = BlackFlowSpirePartDestination.Any,
    int Distance = 0, int ActionPointCost = 1, int ActionPointGain = 0, int HopeGain = 0, int OriginiumGain = 0,
    bool ExpiresOnFloorChange = false, bool RandomDestination = false, bool RequiresObservedTarget = false,
    bool ConvertsIncidentToShop = false);

// PRTS engine-parts catalogue: mechanics only. Text lives in the localization tables.
public static class BlackFlowSpireProcessedParts
{
    public static IReadOnlyList<BlackFlowSpireProcessedPartDefinition> All { get; } =
        Array.AsReadOnly(BlackFlowSpirePartRegistry.AllProcessed.Select(behavior => behavior.ToDefinition()).ToArray());

    public static BlackFlowSpireProcessedPartDefinition Get(BlackFlowSpireProcessedPartKind kind) =>
        BlackFlowSpirePartRegistry.Get(kind).ToDefinition();
}

public sealed class BlackFlowSpireProcessedPart
{
    public int Id { get; set; }
    public BlackFlowSpireProcessedPartKind Kind { get; set; }
    public int RemainingUses { get; set; }
}

// Run-wide inventory: moving to a new floor preserves surviving parts and loadout.
public sealed class BlackFlowSpireEngineInventory
{
    public BlackFlowSpireCollectibleInventory Collectibles { get; set; } = new();
    public int Capacity { get; set; } = 10;
    public int NextId { get; set; }
    public int LastFloorIndex { get; set; } = -1;
    public int? LoadedPartId { get; set; }
    public List<BlackFlowSpireProcessedPart> Parts { get; set; } = [];
    public List<BlackFlowSpireNaturalPart> NaturalParts { get; set; } = [];
    public List<BlackFlowSpireConceptPart> ConceptParts { get; set; } = [];
    public BlackFlowSpireConceptBattle? ConceptBattle { get; set; }
    public List<BlackFlowSpireConceptReward> PendingConceptRewards { get; set; } = [];
    public int ConceptRewardCount { get; set; }
    public int NaturalMovementCount { get; set; }

    [JsonIgnore] public int TotalPartCount => Parts.Count + NaturalParts.Count + ConceptParts.Count;
    [JsonIgnore] public bool IsOverloaded => TotalPartCount > Capacity;
    [JsonIgnore] public BlackFlowSpireProcessedPart? LoadedPart => Parts.FirstOrDefault(part => part.Id == LoadedPartId);

    public BlackFlowSpireProcessedPart Add(BlackFlowSpireProcessedPartKind kind)
    {
        var behavior = BlackFlowSpirePartRegistry.Get(kind);
        var part = new BlackFlowSpireProcessedPart { Id = NextId++, Kind = kind, RemainingUses = behavior.Uses };
        BlackFlowSpireNaturalRules.PartObtained(NaturalParts);
        Parts.Add(part);
        return part;
    }

    public BlackFlowSpireNaturalPart AddNatural(BlackFlowSpireNaturalPartKind kind)
    {
        var behavior = BlackFlowSpirePartRegistry.Get(kind);
        var part = new BlackFlowSpireNaturalPart { Id = NextId++, Kind = kind, Appraisal = behavior.BaseAppraisal };
        BlackFlowSpireNaturalRules.PartObtained(NaturalParts);
        NaturalParts.Add(part);
        behavior.OnSelfObtained(this, part);
        return part;
    }

    public void DiscardNatural(int id)
    {
        if (NaturalParts.RemoveAll(part => part.Id == id) == 0) throw new ArgumentException("Unknown natural part.", nameof(id));
    }

    public BlackFlowSpireConceptPart AddConcept(BlackFlowSpireConceptPartKind kind)
    {
        var behavior = BlackFlowSpirePartRegistry.Get(kind);
        var part = new BlackFlowSpireConceptPart { Id = NextId++, Kind = kind, RemainingActivations = behavior.Activations };
        BlackFlowSpireNaturalRules.PartObtained(NaturalParts);
        ConceptParts.Add(part);
        return part;
    }

    public void DiscardConcept(int id)
    {
        if (ConceptParts.RemoveAll(part => part.Id == id) == 0) throw new ArgumentException("Unknown concept part.", nameof(id));
    }

    public void Load(int? id)
    {
        if (id.HasValue && !Parts.Any(part => part.Id == id && part.RemainingUses > 0))
            throw new ArgumentException("The part is not in the inventory or has no remaining uses.", nameof(id));
        LoadedPartId = id;
    }

    public void Discard(int id)
    {
        if (Parts.RemoveAll(part => part.Id == id) == 0) throw new ArgumentException("Unknown part.", nameof(id));
        if (LoadedPartId == id) LoadedPartId = null;
    }

    public void EnterFloor(int actIndex)
    {
        if (LastFloorIndex == actIndex) return;
        if (LastFloorIndex >= 0)
        {
            foreach (var part in Parts.Where(part => BlackFlowSpirePartRegistry.Get(part.Kind).ExpiresOnFloorChange).ToArray())
                Discard(part.Id);
            foreach (var part in NaturalParts.ToArray())
                BlackFlowSpirePartRegistry.Get(part.Kind).OnFloorChanged(this, part);
        }
        LastFloorIndex = actIndex;
    }

    public void ConsumeLoadedPart()
    {
        var part = LoadedPart ?? throw new InvalidOperationException("No part is loaded.");
        if (--part.RemainingUses == 0) Discard(part.Id);
    }
}
