using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Incidents;

public sealed record BlackFlowSpireIncidentProgress(string EventId, int Stage, int[] SelectedChoices);

public enum IncidentPart { None, Processed, Concept, Natural, CageController, PreciousProcessed }
public enum IncidentRecruit { None, CommonOrUncommon, Rare }
public enum IncidentDestination { None, Reveal, Enter }

public readonly record struct IncidentReward(int Hope = 0, int Gold = 0, int MaxLife = 0, int Shield = 0,
    int ActionPoints = 0, IncidentPart Part = IncidentPart.None, int Collectibles = 0, int FixedCollectible = 0,
    IncidentRecruit Recruit = IncidentRecruit.None, int? Life = null, int HandSize = 0);

public sealed record IncidentChoice(int Id, string Icon, int[] NextStages, IncidentReward Reward = default,
    int GoldCost = 0, int LifeCost = 0, bool HalfLife = false, IncidentDestination Destination = IncidentDestination.None,
    int ActionPointCost = 0, int ProcessedPartCost = 0, int CollectibleCost = 0, bool RequiresCageController = false,
    int ShowWithCollectible = 0, int HideWithCollectible = 0)
{
    public int TargetLifeCost(int current) => HalfLife ? current / 2 : LifeCost;
}

public sealed record IncidentDefinition(string Id, string Background, IReadOnlyDictionary<int, IncidentChoice[]> Stages,
    int MinAct = 0, int MaxAct = 4, bool Repeatable = true, int Weight = 100, BlackFlowSpireNodeContent? GuideTarget = null,
    bool IncludedInIncidentPool = true);
