namespace BlackFlowSpire.Incidents.Definitions;

internal sealed class Normal4Incident : BlackFlowSpireIncidentBehavior
{
    public override string Id => "normal4";
    public override int Order => 9;
    public override string Background => "pic_rogue_6_17";
    public override bool Repeatable => false;

    public override IReadOnlyDictionary<int, IncidentChoice[]> Stages { get; } = DanceStages();

    private static Dictionary<int, IncidentChoice[]> DanceStages()
    {
        var leave = new IncidentChoice(8, "leave", [7]);
        // NEXT_PROB provides alternatives; without source weights use the same uniform draw as other incidents.
        return new()
        {
            [0] = [new(1, "unknown", [1, 3], LifeCost: 1), new(2, "leave", [2])],
            [1] = [new(3, "rogue_6_gold", [4], new(Gold: 40))],
            [3] = [new(4, "hpmax", [4], new(Life: 1))],
            [4] = [new(5, "unknown", [5, 6], LifeCost: 1), leave],
            [5] = [new(6, "population", [8], new(Hope: 2))],
            [6] = [new(7, "hpmax", [8], new(Life: 1))],
            [8] = [new(9, "unknown", [9, 10], LifeCost: 2), leave],
            [9] = [new(10, "scrap_drop", [11], new(Part: IncidentPart.Natural))],
            [10] = [new(11, "hpmax", [11], new(Life: 2))],
            [11] = [new(12, "unknown", [12, 13, 14], LifeCost: 2), leave],
            [12] = [new(13, "scrap_drop", [15], new(Part: IncidentPart.Processed))],
            [13] = [new(14, "rogue_6_gold", [15], new(Gold: 120))],
            [14] = [new(15, "hpmax", [15], new(Life: 2))],
            [15] = [new(16, "unknown", [16, 17], LifeCost: 2), leave],
            [16] = [new(17, "unknown", [18], new(Collectibles: 1))],
            [17] = [new(18, "hpmax", [18], new(Life: 5))],
            [18] = [new(19, "unknown", [19, 20, 21], LifeCost: 3), leave],
            [19] = [new(20, "population", [22], new(Hope: 8))],
            [20] = [new(21, "member", [22], new(HandSize: 1))],
            [21] = [new(22, "hpmax", [22], new(Life: 3))],
            [22] = [new(23, "unknown", [23], LifeCost: 3), leave],
            [23] = [new(24, "unknown", [24], new(Collectibles: 3))],
            [24] = [new(25, "unknown", [25, 26], LifeCost: 3, HideWithCollectible: 223),
                new(28, "unknown", [26], LifeCost: 3, ShowWithCollectible: 223), leave],
            [25] = [new(26, "unknown", [27], new(FixedCollectible: 223))],
            [26] = [new(27, "ap_drop", [24], new(ActionPoints: 1))]
        };
    }
}
