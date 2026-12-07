using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;

namespace BlackFlowSpire.Collectibles;

public abstract class BlackFlowSpireCollectibleBehavior
{
    public abstract int Number { get; }
    public virtual bool SupportsGradedUpgrades => false;
    public virtual bool IsSpecialSource => false;

    public virtual bool CanAcquire(BlackFlowSpireCollectible item) => item.Kind switch
    {
        "RELIC" => true,
        "UPGRADE" => SupportsGradedUpgrades && item.Grade is 3 or 6 or 9,
        _ => false
    };

    public virtual BlackFlowSpireCollectibleGrant OnAcquired(BlackFlowSpireCollectible item,
        BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map, StableRandom random) => default;

    public virtual int GetHandSizeBonus(BlackFlowSpireCollectible owned) => 0;
    public virtual int GetFirstTurnEnergy() => 0;
    public virtual int GetFirstTurnDrawPenalty() => 0;
    public virtual int GetMaxEnergyBonus() => 0;
    public virtual int GetEnergyCostDiscount(BlackFlowSpireEngineInventory inventory) => 0;
    public virtual bool ShufflesCardCosts => false;
    public virtual int GetOtherBondStacks() => 0;
    public virtual int GetDeploymentBuffer() => 0;
    public virtual (int Buffer, decimal AttackBonus) AllyTargetCardBonus => default;
    public virtual bool StunsOnKnockdown => false;

    public virtual int GetAllyTurnHealing(BlackFlowSpireCollectible owned) => 0;
    public virtual decimal GetAllyTurnHealingFraction() => 0m;
    public virtual decimal GetKillHealingFraction() => 0m;
    public virtual (int Turns, decimal LifeFraction) UnhurtTurnBlock => default;
    public virtual (int ThresholdPercent, decimal LifeFraction) LowLifeTurnBlock => default;
    public virtual decimal GetHealingBonus() => 0m;

    public virtual int GetAllySpeedBonus(BlackFlowSpireCollectible owned) => 0;
    public virtual decimal GetGoldSpeedBonus(int originium) => 0m;
    public virtual decimal GetAllyAttackBonus(BlackFlowSpireCollectible owned) => 0m;
    public virtual decimal GetAllyDefenseBonus(BlackFlowSpireCollectible owned) => 0m;
    public virtual decimal GetAllyLifeBonus(BlackFlowSpireCollectible owned, bool hasShield) => 0m;
    public virtual decimal GetLowLifeAllyAttackBonusPerAlly() => 0m;
    public virtual decimal GetHighLifeAllyDefenseBonusPerAlly() => 0m;
    public virtual decimal GetBlockedAllyAttackBonus() => 0m;
    public virtual decimal GetEnemyDefenseReduction() => 0m;
    public virtual decimal GetEnemyLifeReduction() => 0m;
    public virtual decimal GetEnemyLifeMultiplier(int floor) => 1m;
    public virtual decimal GetSpecialEnemyLifeMultiplier(BlackFlowSpireSpecialEncounter encounter) => 1m;
    public virtual int GetSpecialVictoryAttackSpeed(BlackFlowSpireSpecialEncounter encounter) => 0;
    public virtual (decimal Life, decimal Attack) GetPlayerBonuses(int partCount, long appraisal) => default;
    public virtual decimal GetEmployDeploymentMultiplier() => 1m;

    public virtual decimal ModifyBattleGold(decimal amount) => amount;
    public virtual decimal ModifyShopPrice(decimal price) => price;
    public virtual int ModifyEmployHirePrice(int price) => price;
    public virtual int GetWishOfferBonus() => 0;
    public virtual int GetChessboxRecruits(int floor) => 0;
    public virtual int GetFloorEntryRelics(BlackFlowSpireMap map, BlackFlowSpireCollectibleInventory collectibles) => 0;
    public virtual bool CanReenterFloor(BlackFlowSpireCollectibleInventory collectibles) => false;
    public virtual BlackFlowSpireGenerationOptions ModifyGenerationOptions(BlackFlowSpireGenerationOptions options) => options;

    // A full reveal takes precedence over partial reveals, even if the map is already visible.
    public virtual bool RevealsEntireMap(BlackFlowSpireMap map) => false;
    public virtual bool RevealMap(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory, bool countInformation) => false;
    public virtual int GetSurveyReward(BlackFlowSpireMap map, BlackFlowSpireCollectibleInventory collectibles) => 0;

    public virtual bool MakesLastPartUseFree => false;
    public virtual void OnProcessedPartExhausted(BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map,
        BlackFlowSpireProcessedPart part, int stepsTaken) { }
    public virtual bool ReimbursesPartDiscard => false;
    public virtual int GetPartDiscardGold(int saleGold) => 0;

    protected static int GradeAmount(BlackFlowSpireCollectible owned, int basic, int alpha, int beta, int gamma) =>
        owned.Grade switch { 3 => alpha, 6 => beta, 9 => gamma, _ => basic };
}
