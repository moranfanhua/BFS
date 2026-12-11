namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Normal5Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "normal5";
    public override int Order => 10;
    public override string Background => "pic_rogue_6_18";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = new Dictionary<int, IncidentChoice[]>
    {
        [0] = [new(1, "unknown", [1], new(FixedCollectible: 224), ActionPointCost: 3),
            new(2, "unknown", [2], new(FixedCollectible: 224), ProcessedPartCost: 2),
            new(3, "unknown", [3], new(FixedCollectible: 224), CollectibleCost: 210),
            new(4, "ap_drop", [4], new(ActionPoints: 5), RequiresCageController: true),
            new(5, "ap_drop", [5], new(ActionPoints: 1))]
    };
}
