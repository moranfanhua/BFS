namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Res3Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "res3";
    public override int Order => 3;
    public override string Background => "pic_rogue_6_9";

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "scrap_drop", [1], new(Part: IncidentPart.Processed), GoldCost: 40),
            new(2, "scrap_drop", [2], new(Part: IncidentPart.Concept), GoldCost: 40),
            new(3, "scrap_drop", [3], new(Part: IncidentPart.Natural), GoldCost: 40), new(4, "leave", [4])]
    };
}
