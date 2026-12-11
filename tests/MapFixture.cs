using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Tests;

internal static class MapFixture
{
    //  2 (exit)
    //  |
    //  7 --- 8 --- 9
    //  |           |
    // 12 ---13 ---14
    public static BlackFlowSpireMap Create(BlackFlowSpireNodeContent encounter = BlackFlowSpireNodeContent.NormalCombat)
    {
        var map = new BlackFlowSpireMap
        {
            Seed = "travel-fixture",
            ActIndex = 1,
            StartNodeId = 12,
            PositionNodeId = 12,
            BossNodeId = 2,
            Options = new()
            {
                Width = 5, Height = 5, NodeCount = 7, MinimumBossDistance = 2,
                InitialActionPoints = 10, MoveCost = 2, RevealRadius = 1
            },
            Nodes =
            [
                Node(2, 7),
                Node(7, 2, 8, 12),
                Node(8, 7, 9),
                Node(9, 8, 14),
                Node(12, 7, 13),
                Node(13, 12, 14),
                Node(14, 9, 13)
            ]
        };
        var exit = map.GetNode(2);
        exit.Kind = BlackFlowSpireNodeKind.Boss;
        exit.Content = BlackFlowSpireNodeContent.Boss;
        var room = map.GetNode(7);
        room.Kind = encounter == BlackFlowSpireNodeContent.Portal
            ? BlackFlowSpireNodeKind.Event
            : BlackFlowSpireNodeKind.Combat;
        room.Content = encounter;
        map.GetNode(map.StartNodeId).Completed = true;
        BlackFlowSpireFog.RevealNearby(map);
        return map;
    }

    private static BlackFlowSpireNode Node(int id, params int[] neighbors) => new()
    {
        Id = id,
        X = id % 5,
        Y = id / 5,
        Neighbors = [.. neighbors]
    };
}
