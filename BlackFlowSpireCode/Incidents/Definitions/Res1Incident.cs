namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Res1Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "res1";
    public override int Order => 1;
    public override string Background => "pic_rogue_6_7";

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "population", [1], new(Hope: 3)), new(2, "rogue_6_gold", [2], new(Gold: 100))]
    };
}
