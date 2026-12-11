using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Task2Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "task2";
    public override int Order => 8;
    public override string Background => "pic_rogue_6_21";
    public override bool Repeatable => false;
    public override BlackFlowSpireNodeContent? GuideTarget => BlackFlowSpireNodeContent.Employ;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1], new(FixedCollectible: 207)), new(2, "leave", [2])],
        [1] = [new(3, "unknown", [], Destination: IncidentDestination.Enter),
            new(4, "unknown", [], Destination: IncidentDestination.Reveal)]
    };
}
