namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class SurpriseIncident : BlackFlowSpireIncidentBehavior
{
    public override string Id => BlackFlowSpireIncidentRules.SurpriseId;
    public override int Order => 14;
    public override string Background => "pic_rogue_6_34";
    public override bool Repeatable => false;
    public override int Weight => 0;
    public override bool IncludedInIncidentPool => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1], new(FixedCollectible: 210), HideWithCollectible: 210),
            new(12, "rogue_6_gold", [1], new(Gold: 990), ShowWithCollectible: 210)],
        [1] = [new(5, "unknown", [2, 3, 4])],
        [2] = [new(2, "population", [5], new(Hope: 20))],
        [3] = [new(3, "hpmax", [9], new(Shield: 15))],
        [4] = [new(4, "scrap_drop", [11], new(Part: IncidentPart.PreciousProcessed))],
        [5] = [new(6, "unknown", [6, 7, 10])],
        [9] = [new(9, "unknown", [6, 7, 10])],
        [11] = [new(11, "unknown", [6, 7, 10])],
        [6] = [new(7, "hpmax", [8], new(Shield: 15))],
        [7] = [new(8, "scrap_drop", [8], new(Part: IncidentPart.PreciousProcessed))],
        [10] = [new(10, "population", [8], new(Hope: 20))]
    };
}
