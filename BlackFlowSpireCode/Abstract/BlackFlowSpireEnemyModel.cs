using BlackFlowSpire.Combat;
using BlackFlowSpire.Integration;
using MegaCrit.Sts2.Core.Combat;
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
    protected internal MoveState SingleTargetAttack(string moveId, Func<decimal> damage,
        BlackFlowSpireEnemyTargetRule rule = BlackFlowSpireEnemyTargetRule.RandomPlayer, int hits = 1,
        Action<AttackCommand>? presentation = null) =>
        new BlackFlowSpireSingleTargetAttack(this, moveId, damage, rule, hits, presentation);

    /// <summary>Locks a player and the occupied team seats immediately next to them.</summary>
    protected internal MoveState AdjacentSplashAttack(string moveId, Func<decimal> damage, Func<decimal> splashDamage,
        Action<AttackCommand>? presentation = null) =>
        new BlackFlowSpireSingleTargetAttack(this, moveId, damage, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, presentation, splashDamage);

    /// <summary>Releases waves waiting for this event at the next native combat checkpoint.</summary>
    protected void SignalBattleWave(string signal) => BlackFlowSpireBattleWaves.Signal(CombatState, signal);

    protected internal MonsterMoveStateMachine ChangeAttackAtRound(MoveState opening, MoveState finisher, int round)
    {
        var phase = new ConditionalBranchState("ROUND_PHASE");
        phase.AddState(finisher, () => CombatState.RoundNumber >= round);
        phase.AddState(opening, () => true);
        opening.FollowUpState = phase;
        finisher.FollowUpState = finisher;
        return new MonsterMoveStateMachine([phase, opening, finisher], phase);
    }

    protected internal Task UpdateRoundAttack(ICombatState combat, int round, string openingId, string finisherId)
    {
        // A stun can restore the previous move directly, bypassing the phase branch.
        if (combat.RoundNumber >= round && Creature.IsAlive && NextMove.Id == openingId
            && MoveStateMachine?.States.GetValueOrDefault(finisherId) is MoveState finisher)
            SetMoveImmediate(finisher, forceTransition: true);
        return Task.CompletedTask;
    }
}
