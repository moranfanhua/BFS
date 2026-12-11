using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;

namespace BlackFlowSpire.Parts;

public abstract class BlackFlowSpireProcessedPartBehavior : BlackFlowSpirePartBehavior
{
    public abstract BlackFlowSpireProcessedPartKind Kind { get; }
    public abstract int Uses { get; }
    public abstract BlackFlowSpirePartRange Range { get; }
    public virtual BlackFlowSpirePartDestination Destination => BlackFlowSpirePartDestination.Any;
    public virtual int Distance => 0;
    public virtual int ActionPointCost => 1;
    public virtual int ActionPointGain => 0;
    public virtual int HopeGain => 0;
    public virtual int OriginiumGain => 0;
    public virtual bool ExpiresOnFloorChange => false;
    public virtual bool RandomDestination => false;
    public virtual bool RequiresObservedTarget => false;
    public virtual bool ConvertsIncidentToShop => false;

    public virtual bool IsTargetInRange(BlackFlowSpireNode source, BlackFlowSpireNode target)
    {
        var dx = Math.Abs(source.X - target.X);
        var dy = Math.Abs(source.Y - target.Y);
        return Range switch
        {
            BlackFlowSpirePartRange.Straight => (dx == 0 || dy == 0) && dx + dy <= Distance,
            BlackFlowSpirePartRange.AdjacentEight => Math.Max(dx, dy) <= 1,
            BlackFlowSpirePartRange.DiamondTwo => dx + dy <= 2,
            BlackFlowSpirePartRange.Anywhere => true,
            BlackFlowSpirePartRange.SameRowOrColumn => dx == 0 || dy == 0,
            _ => false
        };
    }

    public virtual bool MatchesDestination(BlackFlowSpireMap map, BlackFlowSpireNode node, bool isCombat) => Destination switch
    {
        BlackFlowSpirePartDestination.Any => true,
        BlackFlowSpirePartDestination.NonCombat => !isCombat,
        BlackFlowSpirePartDestination.Combat => isCombat,
        BlackFlowSpirePartDestination.Trader => node.Content == BlackFlowSpireNodeContent.Shop && !isCombat,
        BlackFlowSpirePartDestination.Exit => node.Id == map.BossNodeId
            || node.Details?.VisualId is BlackFlowSpireNodeVisuals.FINAL or BlackFlowSpireNodeVisuals.EVACUATE,
        BlackFlowSpirePartDestination.Incident => node.Content == BlackFlowSpireNodeContent.Event && !isCombat
            && (node.Details?.VisualId == null || node.Details.VisualId == BlackFlowSpireNodeVisuals.INCIDENT),
        _ => false
    };

    public virtual void OnArrived(BlackFlowSpireMap map, BlackFlowSpireNode target) { }

    public override void GrantTo(BlackFlowSpireEngineInventory inventory) => inventory.Add(Kind);

    public BlackFlowSpireProcessedPartDefinition ToDefinition() =>
        new(Kind, Uses, Range, Destination, Distance, ActionPointCost, ActionPointGain, HopeGain, OriginiumGain,
            ExpiresOnFloorChange, RandomDestination, RequiresObservedTarget, ConvertsIncidentToShop);
}
