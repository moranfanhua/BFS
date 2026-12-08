namespace BlackFlowSpire.Topia;

public abstract class BlackFlowSpirePractopiaBehavior : BlackFlowSpireTopiaBehavior
{
    public abstract string Type { get; }
    public override string EffectId => Type;
    public virtual string IconId => Type;
    public virtual string IconBigId => Type;
    public virtual bool IsPositive => false;
    public virtual decimal GetEnemyAttackMultiplier(int level) => 1m;
    public virtual decimal GetEnemyLifeMultiplier(int level) => 1m;
    public virtual int GetExtraHoundProtoPlaceholderCount(int level) => 0;
    public virtual decimal GetSandstormAttackPenalty(int level, bool isSinglePlayer) => 0m;
    public virtual int GetDrawPenaltyIntervalTurns(int level) => 0;
    public virtual decimal GetAllyDamageTakenMultiplier(int level) => 1m;
    public virtual decimal GetPartSaleMultiplier(int level) => 1m;
    public virtual int GetShopSlotReduction(int level) => 0;
    public virtual decimal GetCombatStartAllyLifeLossFraction(int level) => 0m;
    public virtual int GetEnergyLossIntervalTurns(int level) => 0;
    public virtual decimal GetAllyAttackMultiplier(int level) => 1m;
    public virtual decimal GetAllyLifeMultiplier(int level) => 1m;
    public virtual bool GrantsRandomPartOnVictory(int level) => false;
    public virtual bool MasksNodeInfo => false;
    public virtual bool HidesAllyVisualsInCombat => false;

    public virtual IReadOnlyList<BlackFlowSpirePractopiaDefinition> BuildDefinitions()
    {
        const string suffixes = "abc";
        var definitions = new BlackFlowSpirePractopiaDefinition[suffixes.Length];
        for (var i = 0; i < suffixes.Length; i++)
        {
            var id = $"{Type}_{suffixes[i]}";
            var key = $"TOPIA.MAIN.{id}";
            definitions[i] = new(id, Type, IconId, IconBigId, IsPositive, i + 1,
                $"{key}.name", $"{key}.level_name", $"{key}.function_desc", $"{key}.desc");
        }
        return definitions;
    }
}
