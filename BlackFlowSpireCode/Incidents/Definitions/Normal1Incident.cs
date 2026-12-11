namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Normal1Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "normal1";
    public override int Order => 6;
    public override string Background => "pic_rogue_6_14";
    public override int MaxAct => 3;
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "scrap_drop", [1], new(Part: IncidentPart.CageController), LifeCost: 2),
            new(2, "scrap_drop", [2], new(Part: IncidentPart.CageController), GoldCost: 80), new(3, "leave", [3])]
    };
}
