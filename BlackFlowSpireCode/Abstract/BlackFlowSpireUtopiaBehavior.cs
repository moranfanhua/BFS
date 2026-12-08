namespace BlackFlowSpire.Topia;

public abstract class BlackFlowSpireUtopiaBehavior : BlackFlowSpireTopiaBehavior
{
    public abstract string Id { get; }
    public override string EffectId => Id;
    public abstract BlackFlowSpireUtopiaCategory Category { get; }
    public virtual string IconId => Id;
    public virtual bool IsEligibleForRandomPool(bool isMultiplayer) => true;
    public virtual decimal GetAllyDamageMultiplier(bool isFrontlineEnemy) => 1m;
    public virtual int SkillCostDiscount => 0;
    public virtual bool CyclesHandOnSkillPlay => false;
    public virtual decimal EndTurnLifeLossFraction => 0m;
    public virtual int GetAllySpeedBonus(bool hasOtherAliveAlly) => 0;
    public virtual bool RefreshesUnvisitedNodesOnMove => false;
    public virtual bool ForcesResidentStronghold => false;
    public virtual int ExtraResidentCount => 0;
    public virtual int NodeCompletionOriginium => 0;
    public virtual decimal EnemyStatBonusPerOriginium => 0m;
    public virtual int PlayedCardLockChancePercent => 0;
    public virtual int SacrificeCompletionOriginium => 0;

    public BlackFlowSpireUtopiaDefinition ToDefinition()
    {
        var key = $"WEATHER.VARIATION.{Id}";
        return new(Id, Category, IconId, $"{key}.outer_name", $"{key}.inner_name", $"{key}.function_desc", $"{key}.desc");
    }
}
