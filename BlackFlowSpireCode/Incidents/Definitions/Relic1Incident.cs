namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Relic1Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "relic1";
    public override int Order => 11;
    public override string Background => "pic_rogue_6_12";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1], new(FixedCollectible: 123)), new(2, "unknown", [2], new(FixedCollectible: 112)),
            new(3, "unknown", [3], new(FixedCollectible: 251)), new(4, "hpmax", [4], new(MaxLife: 2, Life: 0))]
    };
}
