namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Res4Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "res4";
    public override int Order => 4;
    public override string Background => "pic_rogue_6_10";

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "ap_drop", [1], new(ActionPoints: 2)),
            new(2, "ap_drop", [2], new(ActionPoints: 5), HalfLife: true), new(3, "leave", [3])]
    };
}
