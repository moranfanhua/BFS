using System.Text.Json;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Tests;

public sealed class PortalRulesTests
{
    public static IEnumerable<TheoryDataRow<string, string>> PortalZones =>
        BlackFlowSpirePortalRules.AllDefinitions.Select(zone =>
            new TheoryDataRow<string, string>(zone.ZoneId, zone.UtopiaId));

    [Theory]
    [MemberData(nameof(PortalZones))]
    public void EachPortalZoneProducesAValidMapWithItsUtopia(string zoneId, string utopiaId)
    {
        var map = BlackFlowSpirePortalRules.GeneratePortalMap("portal-layout", 2, 17, zoneId, utopiaId, false);
        var restored = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));

        Assert.True(restored.IsPortal);
        Assert.True(restored.Options.IsPortalMap);
        Assert.Equal(zoneId, restored.PortalZoneId);
        Assert.Equal(utopiaId, Assert.Single(restored.Utopias));
        Assert.Equal(15, restored.Nodes.Count);
        Assert.Equal(restored.StartNodeId, restored.PositionNodeId);
        Assert.DoesNotContain(restored.Nodes, node => node.Content is BlackFlowSpireNodeContent.Boss
            or BlackFlowSpireNodeContent.Final or BlackFlowSpireNodeContent.Portal);
    }

    [Fact]
    public void PaidPortalCanTeleportOnceAfterRestoringProgress()
    {
        var (map, progress) = ArriveAtPortal();
        var engine = new BlackFlowSpireEngineInventory();
        for (var index = 0; index < 4; index++)
            engine.Add(BlackFlowSpireProcessedPartKind.StandardEngine);

        Assert.True(BlackFlowSpirePortalRules.Prepare(map, progress, engine));
        var portal = Assert.IsType<BlackFlowSpirePortalProgress>(progress.PortalProgress);
        Assert.Equal(3, portal.OfferedPartIds.Count);
        Assert.Equal(3, portal.OfferedPartIds.Distinct().Count());
        Assert.False(BlackFlowSpirePortalRules.Prepare(map, progress, engine));
        Assert.False(BlackFlowSpirePortalRules.TrySelectNoPart(map, progress, engine));
        Assert.Null(BlackFlowSpirePortalRules.TryBeginTeleport(map, progress));
        var unofferedPart = Assert.Single(engine.Parts, part => !portal.OfferedPartIds.Contains(part.Id));
        Assert.False(BlackFlowSpirePortalRules.TryPayPart(map, progress, engine, unofferedPart.Id));
        var payment = portal.OfferedPartIds[0];
        engine.Load(payment);

        Assert.True(BlackFlowSpirePortalRules.TryPayPart(map, progress, engine, payment));
        Assert.Equal(BlackFlowSpirePortalStage.Paid, portal.Stage);
        Assert.False(BlackFlowSpirePortalRules.TryPayPart(map, progress, engine, portal.OfferedPartIds[1]));
        Assert.Null(engine.LoadedPartId);
        Assert.DoesNotContain(engine.Parts, part => part.Id == payment);
        Assert.Equal(3, engine.Parts.Count);
        var restoredMap = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var restoredProgress = Assert.IsType<BlackFlowSpireExplorationProgress>(
            JsonSerializer.Deserialize<BlackFlowSpireExplorationProgress>(JsonSerializer.Serialize(progress)));

        var session = Assert.IsType<BlackFlowSpirePortalSession>(
            BlackFlowSpirePortalRules.TryBeginTeleport(restoredMap, restoredProgress));

        Assert.Equal(map.ActIndex, session.SourceActIndex);
        Assert.Equal(7, session.SourceNodeId);
        Assert.Equal(portal.ZoneId, session.Map.PortalZoneId);
        Assert.Equal(portal.UtopiaId, Assert.Single(session.Map.Utopias));
        Assert.Equal(3, session.Progress.ActionPointsRemaining);
        Assert.True(session.Progress.TopiaFloorEntered);
        Assert.True(restoredMap.GetNode(7).Completed);
        Assert.Equal(8, restoredProgress.ActionPointsRemaining);
        Assert.Null(restoredProgress.PendingNodeId);
        Assert.Null(restoredProgress.PortalProgress);
        Assert.Null(BlackFlowSpirePortalRules.TryBeginTeleport(restoredMap, restoredProgress));
    }

    [Theory]
    [InlineData(false, BlackFlowSpirePortalStage.NoPart)]
    [InlineData(true, BlackFlowSpirePortalStage.Declined)]
    public void LeavingPortalWithoutTeleportSettlesArrival(bool decline, BlackFlowSpirePortalStage expected)
    {
        var (map, progress) = ArriveAtPortal();
        var engine = new BlackFlowSpireEngineInventory();
        Assert.True(BlackFlowSpirePortalRules.Prepare(map, progress, engine));
        Assert.False(BlackFlowSpirePortalRules.TryLeave(map, progress));

        var selected = decline
            ? BlackFlowSpirePortalRules.TryDecline(map, progress)
            : BlackFlowSpirePortalRules.TrySelectNoPart(map, progress, engine);

        Assert.True(selected);
        Assert.Equal(expected, progress.PortalProgress?.Stage);
        Assert.True(BlackFlowSpirePortalRules.TryLeave(map, progress));
        Assert.False(BlackFlowSpirePortalRules.IsPending(map, progress));
        Assert.Null(progress.PortalProgress);
        Assert.Null(progress.PendingNodeId);
        Assert.True(map.GetNode(7).Completed);
        Assert.False(BlackFlowSpirePortalRules.TryLeave(map, progress));
    }

    [Fact]
    public void PortalExhaustionWaitsForEncounterThenBlocksMovement()
    {
        var map = BlackFlowSpirePortalRules.GeneratePortalMap(
            "portal-exhaustion", 1, 7, "zone_portal_normal_1_1", "variation_1", false);
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        var target = map.GetNode(map.PositionNodeId).Neighbors[0];
        map.GetNode(target).Kind = BlackFlowSpireNodeKind.Combat;
        map.GetNode(target).Content = BlackFlowSpireNodeContent.NormalCombat;
        progress.ActionPointsRemaining = 1;
        var route = BlackFlowSpireTravelRules.PlanMove(map, progress, target);

        Assert.True(BlackFlowSpirePortalRules.WouldTriggerStepZeroAfterMove(map, progress, route));
        BlackFlowSpireTravelRules.Move(map, progress, target);
        Assert.Equal(0, progress.ActionPointsRemaining);
        Assert.False(BlackFlowSpirePortalRules.TryBeginStepZero(map, progress));
        Assert.False(BlackFlowSpireHuntRules.TryBegin(map, progress));

        Assert.True(BlackFlowSpireTravelRules.CompleteEncounter(map, progress));
        Assert.False(BlackFlowSpireHuntRules.TryBegin(map, progress));
        Assert.True(BlackFlowSpirePortalRules.TryBeginStepZero(map, progress));
        Assert.False(BlackFlowSpirePortalRules.TryBeginStepZero(map, progress));
        Assert.True(BlackFlowSpirePortalRules.BlocksMapClose(map, progress, true, false, true));
        Assert.Throws<InvalidOperationException>(() => BlackFlowSpireTravelRules.PlanMove(map, progress, map.StartNodeId));
    }

    private static (BlackFlowSpireMap Map, BlackFlowSpireExplorationProgress Progress) ArriveAtPortal()
    {
        var map = MapFixture.Create(BlackFlowSpireNodeContent.Portal);
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);

        var arrival = BlackFlowSpireTravelRules.Move(map, progress, 7);

        Assert.False(arrival.RequiresRoom);
        Assert.True(BlackFlowSpirePortalRules.IsPending(map, progress));
        Assert.False(map.GetNode(7).Completed);
        return (map, progress);
    }
}
