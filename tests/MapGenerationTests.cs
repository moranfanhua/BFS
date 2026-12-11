using System.Text.Json;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;

namespace BlackFlowSpire.Tests;

public sealed class MapGenerationTests
{
    [Theory]
    [InlineData(0, 25, BlackFlowSpireNodeContent.Final)]
    [InlineData(1, 35, BlackFlowSpireNodeContent.Boss)]
    [InlineData(2, 45, BlackFlowSpireNodeContent.Final)]
    [InlineData(3, 49, BlackFlowSpireNodeContent.Boss)]
    [InlineData(4, 49, BlackFlowSpireNodeContent.Boss)]
    public void FloorHasExpectedNodeCountAndReachableTerminalExit(
        int floor, int expectedNodeCount, BlackFlowSpireNodeContent expectedExit)
    {
        var snapshots = new HashSet<string>(StringComparer.Ordinal);
        foreach (var seed in new[] { "BFS-01", "BFS-02", "黑流树海", "0" })
        {
            var map = BlackFlowSpireMapGenerator.Generate(seed, floor);
            Assert.Equal(expectedNodeCount, map.Nodes.Count);
            var start = map.GetNode(map.StartNodeId);
            Assert.Equal((map.Options.Width / 2, map.Options.Height / 2), (start.X, start.Y));
            Assert.Equal(start.Id, map.PositionNodeId);
            Assert.True(start.Completed);

            var exit = map.GetNode(map.BossNodeId);
            Assert.Equal(expectedExit, exit.Content);
            Assert.Single(exit.Neighbors);
            Assert.Equal(expectedExit == BlackFlowSpireNodeContent.Final, exit.Repeatable);
            var path = map.FindShortestPath(start.Id, exit.Id);
            Assert.Equal(start.Id, path[0]);
            Assert.Equal(exit.Id, path[^1]);
            Assert.InRange((path.Count - 1) * map.Options.MoveCost, 1, map.Options.InitialActionPoints);

            var saved = BlackFlowSpireMapJson.Serialize(map);
            Assert.Equal(saved, BlackFlowSpireMapJson.Serialize(BlackFlowSpireMapGenerator.Generate(seed, floor)));
            // Compare maps without the seed field, so different inputs alone cannot make the check pass.
            map.Seed = "comparison";
            snapshots.Add(BlackFlowSpireMapJson.Serialize(map));
        }
        Assert.True(snapshots.Count > 1, "Different seeds should produce different maps.");
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(2, 2, 1)]
    public void PassagesAndVantageRespectFloorRestrictions(int floor, int passageCount, int vantageCount)
    {
        var options = BlackFlowSpireFloorPlan.GenerationOptions(floor) with
        {
            AssignTopia = false, DoorPairChancePercent = 100, VantagePointChancePercent = 100
        };
        var map = BlackFlowSpireMapGenerator.Generate("forced-special-nodes", floor, options);

        var passages = map.Nodes.Where(node => node.Content == BlackFlowSpireNodeContent.Door).ToArray();
        Assert.Equal(passageCount, passages.Length);
        Assert.Equal(vantageCount, map.Nodes.Count(node => node.Content == BlackFlowSpireNodeContent.Light));
        Assert.All(passages, passage =>
        {
            Assert.True(passage.Repeatable);
            Assert.True(passage.CanPassThrough);
            var partner = Assert.Single(passages, node => node.Id != passage.Id);
            Assert.Equal(partner.Id, passage.PairedNodeId);
        });
        BlackFlowSpireMapValidator.Validate(map);
    }

    [Fact]
    public void GenerationRejectsActionPointBudgetTooSmallToReachBoundary()
    {
        var options = BlackFlowSpireFloorPlan.GenerationOptions(0) with { InitialActionPoints = 1 };

        var error = Assert.Throws<ArgumentException>(() => BlackFlowSpireMapGenerator.Generate("no-exit", 0, options));

        Assert.Equal("options", error.ParamName);
    }

    [Fact]
    public void SnapshotPreservesVisitedNodesAndAllowsResumingTravel()
    {
        var map = MapFixture.Create();
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        BlackFlowSpireTravelRules.Move(map, progress, 7);
        BlackFlowSpireTravelRules.CompleteEncounter(map, progress);
        var json = BlackFlowSpireMapJson.Serialize(map);

        var restoredMap = BlackFlowSpireMapJson.Deserialize(json);
        var restoredProgress = Assert.IsType<BlackFlowSpireExplorationProgress>(
            JsonSerializer.Deserialize<BlackFlowSpireExplorationProgress>(JsonSerializer.Serialize(progress)));

        Assert.Equal(json, BlackFlowSpireMapJson.Serialize(restoredMap));
        Assert.Equal(7, restoredMap.PositionNodeId);
        Assert.True(restoredMap.GetNode(7).Visited);
        Assert.True(restoredMap.GetNode(7).Completed);
        Assert.True(restoredMap.GetNode(2).Revealed);
        var result = BlackFlowSpireTravelRules.Move(restoredMap, restoredProgress, 8);
        Assert.Equal(6, result.ActionPointsRemaining);
        Assert.Equal(2, restoredProgress.StepsTaken);
        Assert.True(restoredMap.GetNode(7).CreatedByCompletion);
    }

    [Fact]
    public void SnapshotRejectsOneWayRoadOnWriteAndRead()
    {
        var map = MapFixture.Create();
        map.GetNode(7).Neighbors.Remove(map.StartNodeId);

        Assert.Throws<InvalidDataException>(() => BlackFlowSpireMapJson.Serialize(map));
        Assert.Throws<InvalidDataException>(() => BlackFlowSpireMapJson.Deserialize(JsonSerializer.Serialize(map)));
    }
}
