using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Topia;

public interface IBlackFlowSpireTopiaEffect
{
    string EffectId { get; }
    void OnFloorEntered(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress) { }
    void OnAffectedNodePassed(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress, int nodeId) { }
    void OnNodeCompleted(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress, int nodeId) { }
    void OnTopiaCleared(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress? progress, BlackFlowSpireTopiaClearNotice notice) { }
}
