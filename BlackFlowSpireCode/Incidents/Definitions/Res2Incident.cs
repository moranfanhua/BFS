namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Res2Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "res2";
    public override int Order => 2;
    public override string Background => "pic_rogue_6_8";

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "hpmax", [1], new(MaxLife: 3)), new(2, "hpmax", [2], new(Shield: 5)), new(3, "leave", [3])]
    };
}
