namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Hire1Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "hire1";
    public override int Order => 13;
    public override string Background => "pic_rogue_6_19";

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "stashed_recruit", [1], new(Hope: 2, Recruit: IncidentRecruit.CommonOrUncommon)),
            new(2, "stashed_recruit", [2], new(Recruit: IncidentRecruit.Rare)), new(3, "leave", [3])]
    };
}
