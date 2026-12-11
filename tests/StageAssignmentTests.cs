using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Serialization;
using BlackFlowSpire.Stages;

namespace BlackFlowSpire.Tests;

public sealed class StageAssignmentTests
{
    private const string Region = "OVERGROWTH";
    private const string BossEncounter = "ENCOUNTER.VANTOM_BOSS";

    [Fact]
    public void CombatNodesUseTheirMatchingStageVariantsAndSaveBossAssignment()
    {
        var map = MapFixture.Create();
        var elite = map.GetNode(8);
        elite.Kind = BlackFlowSpireNodeKind.Combat;
        elite.Content = BlackFlowSpireNodeContent.EliteCombat;

        var assignments = BlackFlowSpireStageAssignments.Build(map, Region, BossEncounter);

        Assert.Equal(new[] { 2, 7, 8 }, assignments.Keys.Order());
        Assert.Equal(BlackFlowSpireBattleVariant.Normal, assignments[7].Stage.Variant);
        Assert.Equal(BlackFlowSpireBattleVariant.Emergency, assignments[8].Stage.Variant);
        var boss = assignments[map.BossNodeId];
        Assert.Equal(BossEncounter, boss.EncounterId);
        Assert.Equal("VANTOM.BOSS", boss.Stage.VersionId);
        Assert.Equal(BlackFlowSpireBattleVariant.Boss, boss.Stage.Variant);
        map.GetNode(map.BossNodeId).CombatSetup = new()
        {
            EncounterId = boss.EncounterId,
            Seed = boss.Seed,
            Stage = boss.Stage,
            Enemies = [new("MONSTER.VANTOM", null)]
        };

        var loaded = BlackFlowSpireMapJson.Deserialize(BlackFlowSpireMapJson.Serialize(map));
        var saved = Assert.IsType<BlackFlowSpireCombatSetup>(loaded.GetNode(loaded.BossNodeId).CombatSetup);
        Assert.Equal(boss.Seed, saved.Seed);
        Assert.Equal(BossEncounter, saved.EncounterId);
        Assert.Equal(boss.Stage.VersionId, saved.Stage?.VersionId);
        Assert.Equal(new BlackFlowSpireEnemySlot("MONSTER.VANTOM", null), Assert.Single(saved.Enemies));
    }

    [Fact]
    public void GoldPortalReusesOneNormalStageAcrossCombatNodes()
    {
        var map = BlackFlowSpirePortalRules.GeneratePortalMap(
            "uniform-gold", 2, 17, "zone_portal_normal_7_1", "variation_7", false);
        var expectedCombat = map.Nodes.Where(node => node.Kind == BlackFlowSpireNodeKind.Combat)
            .Select(node => node.Id).Order().ToArray();

        var assignments = BlackFlowSpireStageAssignments.Build(map, Region, BossEncounter);

        Assert.True(expectedCombat.Length > 1);
        Assert.Equal(expectedCombat, assignments.Keys.Order());
        Assert.Single(assignments.Values.Select(assignment => assignment.Stage.StageId).Distinct());
        Assert.All(assignments.Values,
            assignment => Assert.Equal(BlackFlowSpireBattleVariant.Normal, assignment.Stage.Variant));
    }
}
