namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Res5Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "res5";
    public override int Order => 5;
    public override string Background => "pic_rogue_6_11";

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1], new(Collectibles: 1), GoldCost: 40),
            new(2, "unknown", [2], new(Collectibles: 3), GoldCost: 100), new(3, "leave", [3])]
    };
}
