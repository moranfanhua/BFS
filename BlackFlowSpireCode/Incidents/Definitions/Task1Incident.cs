using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Task1Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "task1";
    public override int Order => 7;
    public override string Background => "pic_rogue_6_20";
    public override bool Repeatable => false;
    public override BlackFlowSpireNodeContent? GuideTarget => BlackFlowSpireNodeContent.BattleSavage;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "member", [1], new(FixedCollectible: 208)), new(2, "leave", [])],
        [1] = [new(3, "unknown", [], Destination: IncidentDestination.Enter),
            new(4, "unknown", [], Destination: IncidentDestination.Reveal)]
    };
}
