namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Relic2Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "relic2";
    public override int Order => 12;
    public override string Background => "pic_rogue_6_13";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1], new(FixedCollectible: 130)), new(2, "unknown", [2], new(FixedCollectible: 131)),
            new(3, "leave", [3])]
    };
}
