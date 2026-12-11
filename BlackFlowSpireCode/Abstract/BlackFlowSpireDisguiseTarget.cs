using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlackFlowSpire.Enemies;

/// <summary>A monster whose moves can be performed by its own creature or by a disguise.</summary>
public abstract class BlackFlowSpireDisguiseTarget : BlackFlowSpireEnemyModel
{
    protected internal abstract MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor);

    protected internal virtual Task UpdateDisguiseMoves(BlackFlowSpireEnemyModel actor, ICombatState combat) => Task.CompletedTask;

    protected sealed override MonsterMoveStateMachine GenerateMoveStateMachine() => BuildDisguiseMoves(this);

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        UpdateDisguiseMoves(this, combatState);
}
