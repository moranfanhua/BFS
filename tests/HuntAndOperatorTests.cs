using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Parts;

namespace BlackFlowSpire.Tests;

public sealed class HuntAndOperatorTests
{
    [Fact]
    public void HuntStartsAfterLastActionPointAndRequiresNoticeAndBattle()
    {
        var map = MapFixture.Create();
        var progress = BlackFlowSpireTravelRules.CreateProgress(map);
        var engine = new BlackFlowSpireEngineInventory();
        progress.ActionPointsRemaining = 2;
        var route = BlackFlowSpireTravelRules.PlanMove(map, progress, 13);

        Assert.False(BlackFlowSpireHuntRules.TryBegin(map, progress, engine));
        Assert.True(BlackFlowSpireHuntRules.WouldTriggerAfterMove(map, progress, route));
        BlackFlowSpireTravelRules.Move(map, progress, 13);
        Assert.True(BlackFlowSpireHuntRules.TryBegin(map, progress, engine));
        Assert.Equal(BlackFlowSpireHuntPhase.NoticePending, progress.HuntPhase);
        Assert.Throws<InvalidOperationException>(() => BlackFlowSpireTravelRules.PlanMove(map, progress, 14));
        Assert.False(BlackFlowSpireHuntRules.StartBattle(progress, engine));

        Assert.True(BlackFlowSpireHuntRules.ConfirmNotice(progress));
        Assert.Equal(BlackFlowSpireHuntPhase.AwaitingBattle, progress.HuntPhase);
        Assert.False(BlackFlowSpireHuntRules.WinBattle(progress));
        Assert.True(BlackFlowSpireHuntRules.StartBattle(progress, engine));
        Assert.Equal(BlackFlowSpireHuntPhase.InBattle, progress.HuntPhase);
        Assert.True(BlackFlowSpireHuntRules.WinBattle(progress));
        Assert.Equal(BlackFlowSpireHuntPhase.Won, progress.HuntPhase);
        Assert.False(BlackFlowSpireHuntRules.TryBegin(map, progress, engine));
    }

    [Fact]
    public void OperatorRotationVisitsEachPlayerOnceAndDoesNotRepeatAcrossRounds()
    {
        ulong[] connected = [30, 10, 20, 30];
        var turn = new BlackFlowSpireOperatorTurn();
        var draws = new List<ulong>();
        for (var draw = 0; draw < 6; draw++)
        {
            turn.Draw("operators", 1, connected);
            draws.Add(Assert.IsType<ulong>(turn.PlayerId));
        }

        Assert.Equal(new ulong[] { 10, 20, 30 }, draws.Take(3).Order());
        Assert.Equal(new ulong[] { 10, 20, 30 }, draws.Skip(3).Order());
        Assert.NotEqual(draws[2], draws[3]);
        Assert.Equal(6, turn.Number);
        Assert.Empty(turn.Remaining);
    }

    [Fact]
    public void OperatorRotationSkipsDisconnectedPlayerAndKeepsTurnWhenNobodyIsOnline()
    {
        var turn = new BlackFlowSpireOperatorTurn
        {
            PlayerId = 10, Number = 1, Remaining = [20, 30]
        };

        turn.Draw("operators", 1, [10, 30]);

        Assert.Equal(30UL, turn.PlayerId);
        Assert.Equal(2, turn.Number);
        Assert.Empty(turn.Remaining);
        turn.Draw("operators", 1, []);
        Assert.Equal(30UL, turn.PlayerId);
        Assert.Equal(2, turn.Number);
    }
}
