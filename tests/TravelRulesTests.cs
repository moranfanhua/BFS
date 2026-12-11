using System.Text.Json;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Tests;

public sealed class TravelRulesTests
{
    [Fact]
    public void TravelTakesLongerLegalRouteAroundUnfinishedCombat()
    {
        var map = MapFixture.Create();
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);

        Assert.Equal(new[] { 12, 7, 8 }, map.FindShortestPath(12, 8));
        var route = BlackFlowSpireTravelRules.PlanMove(map, progress, 8);
        Assert.Equal(new[] { 12, 13, 14, 9, 8 }, route.NodeIds);
        Assert.Equal(8, route.ActionPointCost);
        Assert.DoesNotContain(2, BlackFlowSpireTravelRules.FindRoutes(map).Keys);

        var arrival = BlackFlowSpireTravelRules.Move(map, progress, 8);

        Assert.Equal(8, map.PositionNodeId);
        Assert.Equal(2, arrival.ActionPointsRemaining);
        Assert.Equal(4, progress.StepsTaken);
        Assert.False(arrival.RequiresRoom);
        Assert.Null(progress.PendingNodeId);
        Assert.All(route.NodeIds.Skip(1), id =>
        {
            Assert.True(map.GetNode(id).Visited);
            Assert.True(map.GetNode(id).Completed);
        });
        Assert.False(map.GetNode(7).Visited);
        Assert.False(map.GetNode(7).Completed);
    }

    [Fact]
    public void UnaffordableMoveLeavesMapAndProgressUnchanged()
    {
        var map = MapFixture.Create();
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        progress.ActionPointsRemaining = 7;
        var beforeMap = BlackFlowSpireMapJson.Serialize(map);
        var beforeProgress = JsonSerializer.Serialize(progress);

        Assert.Throws<InvalidOperationException>(() => BlackFlowSpireTravelRules.Move(map, progress, 8));

        Assert.Equal(beforeMap, BlackFlowSpireMapJson.Serialize(map));
        Assert.Equal(beforeProgress, JsonSerializer.Serialize(progress));
    }

    [Fact]
    public void CombatBlocksFurtherTravelUntilResolvedAndIsClearedOnDeparture()
    {
        var map = MapFixture.Create();
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);

        Assert.Throws<InvalidOperationException>(() =>
            BlackFlowSpireTravelRules.Move(map, progress, 7, enterDestination: false));
        Assert.Equal(12, map.PositionNodeId);
        Assert.Equal(10, progress.ActionPointsRemaining);

        var combat = BlackFlowSpireTravelRules.Move(map, progress, 7);
        Assert.True(combat.RequiresRoom);
        Assert.Equal(7, progress.PendingNodeId);
        Assert.Equal(8, progress.ActionPointsRemaining);
        Assert.Throws<InvalidOperationException>(() => BlackFlowSpireTravelRules.Move(map, progress, 8));
        Assert.Equal(7, map.PositionNodeId);
        Assert.Equal(8, progress.ActionPointsRemaining);

        Assert.True(BlackFlowSpireTravelRules.CompleteEncounter(map, progress));
        Assert.False(BlackFlowSpireTravelRules.CompleteEncounter(map, progress));
        Assert.Null(progress.PendingNodeId);
        Assert.True(map.GetNode(7).Completed);

        BlackFlowSpireTravelRules.Move(map, progress, 8);
        Assert.Equal(BlackFlowSpireNodeContent.Empty, map.GetNode(7).Content);
        Assert.True(map.GetNode(7).CreatedByCompletion);
        Assert.Equal(2, progress.StepsTaken);
    }

    [Fact]
    public void FogFollowsRoadsAndReturnsOnlyNewlyRevealedNodes()
    {
        var map = MapFixture.Create();

        Assert.Equal(new[] { 7, 12, 13 }, map.Nodes.Where(node => node.Revealed).Select(node => node.Id));
        Assert.Equal(new[] { 14 }, BlackFlowSpireFog.MoveToAdjacent(map, 13));
        Assert.False(map.GetNode(8).Revealed);
        Assert.Equal(new[] { 8 }, BlackFlowSpireFog.RevealInCoordinateRange(map, 13, 1));
        Assert.Empty(BlackFlowSpireFog.RevealNearby(map));
        Assert.True(map.GetNode(7).Revealed);
    }

    [Theory]
    [InlineData(false, 13, 1)]
    [InlineData(true, 8, 2)]
    public void PassageChoiceResolvesOnceWithoutAnotherActionPointCharge(
        bool usePassage, int expectedPosition, int expectedSteps)
    {
        var map = MapFixture.Create();
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        var entrance = map.GetNode(13);
        var exit = map.GetNode(8);
        SetPassage(entrance, exit.Id);
        SetPassage(exit, entrance.Id);
        BlackFlowSpireTravelRules.Move(map, progress, entrance.Id);
        Assert.True(BlackFlowSpirePassageRules.IsPending(map, progress));

        var result = BlackFlowSpirePassageRules.Resolve(map, progress, usePassage);

        Assert.Equal(expectedPosition, result.NodeId);
        Assert.Equal(expectedPosition, map.PositionNodeId);
        Assert.Equal(8, result.ActionPointsRemaining);
        Assert.Equal(expectedSteps, progress.StepsTaken);
        Assert.True(entrance.Completed);
        Assert.Equal(usePassage, exit.Visited);
        Assert.Equal(usePassage, exit.Completed);
        Assert.Null(progress.PendingNodeId);
        Assert.Throws<InvalidOperationException>(() => BlackFlowSpirePassageRules.Resolve(map, progress, true));
    }

    [Fact]
    public void JetpackJumpsToDestinationAndConsumesItsOnlyUse()
    {
        var map = MapFixture.Create();
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        var engine = new BlackFlowSpireEngineInventory();
        var part = engine.Add(BlackFlowSpireProcessedPartKind.DisposableJetpack);
        engine.Load(part.Id);

        var route = BlackFlowSpireTravelRules.PlanMove(map, progress, 8, engine);
        Assert.Equal(new[] { 12, 8 }, route.NodeIds);
        Assert.Equal(part.Id, route.ProcessedPartId);
        var arrival = BlackFlowSpireTravelRules.Move(map, progress, 8, inventory: engine);

        Assert.Equal(8, map.PositionNodeId);
        Assert.Equal(10, arrival.ActionPointsRemaining);
        Assert.Equal(1, progress.StepsTaken);
        Assert.True(map.GetNode(8).Completed);
        Assert.False(map.GetNode(7).Visited);
        Assert.Empty(engine.Parts);
        Assert.Null(engine.LoadedPartId);
    }

    private static void SetPassage(BlackFlowSpireNode node, int pairedId)
    {
        node.Kind = BlackFlowSpireNodeKind.Event;
        node.Content = BlackFlowSpireNodeContent.Door;
        node.Repeatable = true;
        node.CanPassThrough = true;
        node.PairedNodeId = pairedId;
    }
}
