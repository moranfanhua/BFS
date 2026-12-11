namespace BlackFlowSpire.Parts;

public abstract class BlackFlowSpirePartBehavior
{
    public abstract string IconId { get; }
    public virtual int? PurchaseOriginium => null;
    public bool IsSoldAtTrader => PurchaseOriginium.HasValue;

    public abstract void GrantTo(BlackFlowSpireEngineInventory inventory);
}
