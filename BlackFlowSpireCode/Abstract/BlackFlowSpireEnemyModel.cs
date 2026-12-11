using BlackFlowSpire.Combat;
using BlackFlowSpire.Integration;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Enemies;

/// <summary>Base model for a BlackFlowSpire enemy that can appear in multiple encounters.</summary>
public abstract class BlackFlowSpireEnemyModel : ModMonsterTemplate
{
    /// <summary>The enemy ID in the source blackflow data. Formations use the model's own <c>Id</c>.</summary>
    public abstract string SourceEnemyId { get; }

    /// <summary>Creates an attack that announces and keeps one target for all its hits.</summary>
    protected MoveState SingleTargetAttack(string moveId, Func<decimal> damage,
        BlackFlowSpireEnemyTargetRule rule = BlackFlowSpireEnemyTargetRule.RandomPlayer, int hits = 1,
        Action<AttackCommand>? presentation = null) =>
        new BlackFlowSpireSingleTargetAttack(this, moveId, damage, rule, hits, presentation);

    /// <summary>Releases waves waiting for this event at the next native combat checkpoint.</summary>
    protected void SignalBattleWave(string signal) => BlackFlowSpireBattleWaves.Signal(CombatState, signal);
}
