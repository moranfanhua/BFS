using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Topia;

public abstract class BlackFlowSpireTopiaBehavior : IBlackFlowSpireTopiaEffect
{
    public abstract string EffectId { get; }
    public abstract int Order { get; }

    public virtual void OnFloorEntered(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) { }
    public virtual void OnAffectedNodePassed(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress, int nodeId) { }
    public virtual void OnNodeCompleted(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, int nodeId) { }
    public virtual void OnTopiaCleared(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress, BlackFlowSpireTopiaClearNotice notice) { }
}
