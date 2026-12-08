using BlackFlowSpire.Map.Presentation;

namespace BlackFlowSpire.Parts;

public abstract class BlackFlowSpireConceptPartBehavior : BlackFlowSpirePartBehavior
{
    public abstract BlackFlowSpireConceptPartKind Kind { get; }
    public abstract BlackFlowSpireConceptTrigger Trigger { get; }
    public virtual int? Activations => null;
    public virtual int AttackSpeed => 0;
    public virtual int VictoryRelics => 0;
    public virtual int Relics => 0;
    public virtual int RareRelics => 0;
    public virtual int Shield => 0;
    public virtual int ProcessedParts => 0;
    public virtual bool RevealAll => false;

    public virtual bool MatchesArrival(bool isCombat, string? visualId) => Trigger switch
    {
        BlackFlowSpireConceptTrigger.Combat => isCombat,
        BlackFlowSpireConceptTrigger.NonCombat => !isCombat,
        BlackFlowSpireConceptTrigger.AnyNode => true,
        BlackFlowSpireConceptTrigger.Wish => visualId == BlackFlowSpireNodeVisuals.WISH,
        BlackFlowSpireConceptTrigger.Exchange => visualId == BlackFlowSpireNodeVisuals.SACRIFICE,
        BlackFlowSpireConceptTrigger.Vantage => visualId == BlackFlowSpireNodeVisuals.LIGHT,
        BlackFlowSpireConceptTrigger.Rest => visualId == BlackFlowSpireNodeVisuals.REST,
        _ => false
    };

    public virtual bool MatchesNaturalSale(int appraisal) =>
        appraisal >= 50 && Trigger == BlackFlowSpireConceptTrigger.ValuableNaturalSale;

    public virtual void ApplyEffects(BlackFlowSpireConceptEffects effects)
    {
        effects.AttackSpeed += AttackSpeed;
        effects.VictoryRelics += VictoryRelics;
        effects.Relics += Relics;
        effects.RareRelics += RareRelics;
        effects.Shield += Shield;
        effects.ProcessedParts += ProcessedParts;
        effects.RevealAll |= RevealAll;
    }

    public override void GrantTo(BlackFlowSpireEngineInventory inventory) => inventory.AddConcept(Kind);

    public BlackFlowSpireConceptPartDefinition ToDefinition() =>
        new(Kind, Trigger, Activations, AttackSpeed, VictoryRelics, Relics, RareRelics, Shield, ProcessedParts, RevealAll);
}
