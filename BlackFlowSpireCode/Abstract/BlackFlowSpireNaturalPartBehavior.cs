using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Parts;

public abstract class BlackFlowSpireNaturalPartBehavior : BlackFlowSpirePartBehavior
{
    public abstract BlackFlowSpireNaturalPartKind Kind { get; }
    public abstract int BaseAppraisal { get; }
    public virtual bool RefreshesTraderOnSale => false;
    public virtual int MovementPaymentOriginium => 0;
    public virtual int MovementPaymentAppraisalGain => 0;

    public virtual void OnSelfObtained(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self) { }
    public virtual void OnOtherPartObtained(BlackFlowSpireNaturalPart self) { }
    public virtual void OnNodesRevealed(BlackFlowSpireNaturalPart self, int count) { }
    public virtual void OnDistanceMoved(BlackFlowSpireNaturalPart self, int distance) { }
    public virtual void OnJourneyFinished(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self) { }
    public virtual void OnNodeEntered(BlackFlowSpireMap map, BlackFlowSpireNode node, bool isCombat, BlackFlowSpireNaturalPart self) { }
    public virtual void OnCardObtained(BlackFlowSpireNaturalPart self) { }
    public virtual void OnCombatFinished(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self, int targetLifeLost) { }
    public virtual void OnFloorChanged(BlackFlowSpireEngineInventory inventory, BlackFlowSpireNaturalPart self) { }

    public override void GrantTo(BlackFlowSpireEngineInventory inventory) => inventory.AddNatural(Kind);

    public BlackFlowSpireNaturalPartDefinition ToDefinition() => new(Kind, BaseAppraisal);
}
