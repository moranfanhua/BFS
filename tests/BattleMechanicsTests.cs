using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class BattleMechanicsTests
{
    [Fact]
    public void WaveSnapshotPreservesTriggerAndSpawnOrderAcrossPeers()
    {
        var map = MapFixture.Create();
        var stage = BlackFlowSpireStageAssignments.Build(map, "OVERGROWTH", "ENCOUNTER.VANTOM_BOSS")[2].Stage;
        var sourceEnemies = new BlackFlowSpireEnemySlot[] { new("MONSTER.NIBBIT", null), new("MONSTER.VANTOM", "rear") };
        stage.Waves.Add(new(sourceEnemies, EarliestRound: 2, WaitForClear: false, Signal: "phase_two"));
        var copy = stage.Copy();
        sourceEnemies[0] = new("MONSTER.INKLET", null);
        map.GetNode(2).CombatSetup = new()
        {
            EncounterId = copy.SourceEncounterId, Seed = 7, Stage = copy, Enemies = [new("MONSTER.VANTOM", null)]
        };

        var replayed = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var wave = Assert.Single(replayed.GetNode(2).CombatSetup!.Stage!.Waves);
        Assert.Equal(new[] { "MONSTER.NIBBIT", "MONSTER.VANTOM" }, wave.Enemies.Select(enemy => enemy.MonsterId));
        Assert.Equal("rear", wave.Enemies[1].Slot);
        var signals = new HashSet<string>(StringComparer.Ordinal);
        Assert.False(wave.IsReady(2, false, signals));
        signals.Add("phase_two");
        Assert.False(wave.IsReady(1, true, signals));
        Assert.True(wave.IsReady(2, false, signals));
    }

    [Fact]
    public void ClearWaveUsesAuthoredOrderAndReservesNamedSlotsBeforeAutoPlacement()
    {
        var wave = new BlackFlowSpireBattleWave([new("MONSTER.NIBBIT", null), new("MONSTER.VANTOM", "front")]);
        var signals = new HashSet<string>();
        Assert.False(wave.IsReady(4, false, signals));
        Assert.True(wave.IsReady(0, true, signals));
        Assert.True(wave.IsReady(4, true, signals));
        Assert.Null(wave.PlaceInSlots(["front", "middle", "rear"], ["front"]));

        var host = wave.PlaceInSlots(["front", "middle", "rear"], ["middle", "elsewhere"]);
        var peer = wave.PlaceInSlots(["front", "middle", "rear"], ["elsewhere", "middle"]);
        Assert.NotNull(host);
        Assert.NotNull(peer);
        Assert.Equal(new[] { "rear", "front" }, host.Select(enemy => enemy.Slot));
        Assert.Equal(host.ToArray(), peer.ToArray());
    }

    [Fact]
    public void DisguisesStayWithIndividualEnemiesAcrossSnapshotAndWavePlacement()
    {
        var map = MapFixture.Create();
        var stage = BlackFlowSpireStageAssignments.Build(map, "OVERGROWTH", "ENCOUNTER.VANTOM_BOSS")[2].Stage;
        var armor = new BlackFlowSpireEnemySlot("MONSTER.HOLLOW_PLANT", null, "MONSTER.R11_ASSAULT_ARMOR");
        var hound = new BlackFlowSpireEnemySlot("MONSTER.HOLLOW_PLANT", null, "MONSTER.MILITARY_HOUND");
        stage.Waves.Add(new([hound, armor]));
        map.GetNode(2).CombatSetup = new()
        {
            EncounterId = stage.SourceEncounterId, Seed = 7, Stage = stage.Copy(), Enemies = [armor, hound]
        };

        var replay = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map)).GetNode(2).CombatSetup!;
        Assert.Equal(new[] { armor, hound }, replay.Enemies);
        var placed = Assert.Single(replay.Stage!.Waves).PlaceInSlots(["front", "rear"], []);
        Assert.Equal(new[] { hound with { Slot = "front" }, armor with { Slot = "rear" } }, placed);
    }

    [Theory]
    [InlineData(BlackFlowSpireEnemyTargetRule.RandomPlayer)]
    [InlineData(BlackFlowSpireEnemyTargetRule.LowestHealthAlly)]
    public void TargetSelectionUsesCombatIdsAndIgnoresPeerEnumerationOrder(BlackFlowSpireEnemyTargetRule rule)
    {
        (uint Id, int Health)[] candidates = [(9, 12), (1, 0), (6, 12), (4, 20)];
        var host = BlackFlowSpireEnemyTargeting.Select(candidates, rule, new("peer-test", 1, "enemies/3"));
        var peer = BlackFlowSpireEnemyTargeting.Select(candidates.Reverse(), rule, new("peer-test", 1, "enemies/3"));
        Assert.Equal(host, peer);
        Assert.Contains(host!.Value, new uint[] { 4, 6, 9 });
        if (rule == BlackFlowSpireEnemyTargetRule.LowestHealthAlly) Assert.Equal(6u, host);
    }

    [Fact]
    public void EncounterWithNoLivingTargetsDoesNotPickAnId()
    {
        Assert.Null(BlackFlowSpireEnemyTargeting.Select([(0u, 0)], BlackFlowSpireEnemyTargetRule.RandomPlayer,
            new("empty", 0, "enemies/0")));
    }

    [Fact]
    public void SplashUsesTheAdjacentTeamSeatsWithoutWrappingOrSkippingGaps()
    {
        Assert.Equal(((uint?)7, (uint?)2), BlackFlowSpireEnemyTargeting.AdjacentPlayerSeats([7, 9, 2, 5], 9));
        Assert.Equal((null, (uint?)9), BlackFlowSpireEnemyTargeting.AdjacentPlayerSeats([7, 9, 2], 7));
        Assert.Equal(((uint?)9, null), BlackFlowSpireEnemyTargeting.AdjacentPlayerSeats([7, 9, 2], 2));
        Assert.Equal(((uint?)7, null), BlackFlowSpireEnemyTargeting.AdjacentPlayerSeats([7, 9, null, 5], 9));
        Assert.Equal((null, null), BlackFlowSpireEnemyTargeting.AdjacentPlayerSeats([9], 9));
    }
}
