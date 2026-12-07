using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;
using static BlackFlowSpire.Collectibles.BlackFlowSpireCollectibleRegistry;

namespace BlackFlowSpire.Collectibles;

public readonly record struct BlackFlowSpireCollectibleGrant(int MaxLife = 0, int Life = 0, int Shield = 0,
    int Originium = 0, int Hope = 0);

public static class BlackFlowSpireCollectibleRules
{
    public static bool CanAcquire(BlackFlowSpireCollectible item) => Find(item.Number)?.CanAcquire(item) == true;

    internal static bool CanRollRandomReward(BlackFlowSpireCollectible item) => IsDrawCandidate(item, excludeSpecialSources: true);

    private static bool IsDrawCandidate(BlackFlowSpireCollectible item, bool excludeSpecialSources) =>
        item.Kind == "RELIC" && Find(item.Number) is { } behavior && behavior.CanAcquire(item)
        && (!excludeSpecialSources || !behavior.IsSpecialSource);

    internal static BlackFlowSpireCollectible? Draw(StableRandom random, HashSet<string> excluded, bool rare,
        bool battleReward = false)
    {
        var candidates = BlackFlowSpireCollectibleCatalog.All.Where(item => IsDrawCandidate(item, battleReward)
            && (!rare || item.Rarity == "SUPER_RARE")
            && !BlackFlowSpireCollectibleCatalog.Family(item.Number).Any(member => excluded.Contains(member.Id))).ToArray();
        return candidates.Length == 0 ? null : candidates[random.Next(candidates.Length)];
    }

    public static BlackFlowSpireCollectibleGrant OnAcquired(
        BlackFlowSpireCollectible item, BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map)
    {
        var random = new StableRandom(map.Seed, map.ActIndex, $"collectible/{item.Id}");
        return Find(item.Number)?.OnAcquired(item, inventory, map, random) ?? default;
    }

    internal static bool RevealMap(BlackFlowSpireMap map, BlackFlowSpireEngineInventory inventory, bool countInformation = true)
    {
        var owned = GetOwned(inventory.Collectibles).ToArray();
        foreach (var (_, behavior) in owned)
            if (behavior.RevealsEntireMap(map))
                return behavior.RevealMap(map, inventory, countInformation);

        var revealed = false;
        foreach (var (_, behavior) in owned)
            revealed |= behavior.RevealMap(map, inventory, countInformation);
        return revealed;
    }

    public static int SurveyReward(BlackFlowSpireMap map, BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetSurveyReward(map, collectibles));

    internal static int FirstTurnEnergy(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetFirstTurnEnergy());

    internal static int HandSizeBonus(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetHandSizeBonus(entry.Item));

    internal static int ChessboxRecruits(BlackFlowSpireCollectibleInventory collectibles, int floor) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetChessboxRecruits(floor));

    internal static int SpecialVictoryAttackSpeed(BlackFlowSpireCollectibleInventory collectibles, BlackFlowSpireSpecialEncounter encounter) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetSpecialVictoryAttackSpeed(encounter));

    internal static int AllyTurnHealing(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetAllyTurnHealing(entry.Item));

    public static int AllySpeedBonus(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetAllySpeedBonus(entry.Item));

    public static decimal AllyAttack(BlackFlowSpireCollectibleInventory collectibles) =>
        1m + GetOwned(collectibles).Sum(entry => entry.Behavior.GetAllyAttackBonus(entry.Item));

    public static decimal AllyDefense(BlackFlowSpireCollectibleInventory collectibles) =>
        1m + GetOwned(collectibles).Sum(entry => entry.Behavior.GetAllyDefenseBonus(entry.Item));

    public static decimal EnemyDefense(BlackFlowSpireCollectibleInventory collectibles) =>
        1m - GetOwned(collectibles).Sum(entry => entry.Behavior.GetEnemyDefenseReduction());

    public static decimal EnemyLife(BlackFlowSpireCollectibleInventory collectibles, int floor)
    {
        var owned = GetOwned(collectibles).ToArray();
        var life = 1m - owned.Sum(entry => entry.Behavior.GetEnemyLifeReduction());
        return owned.Aggregate(life, (value, entry) => value * entry.Behavior.GetEnemyLifeMultiplier(floor));
    }

    public static decimal Healing(BlackFlowSpireCollectibleInventory collectibles) =>
        1m + GetOwned(collectibles).Sum(entry => entry.Behavior.GetHealingBonus());

    internal static decimal AllyLifeBonus(BlackFlowSpireCollectibleInventory collectibles, bool hasShield) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetAllyLifeBonus(entry.Item, hasShield));

    public static (decimal Life, decimal Attack) PlayerModifiers(BlackFlowSpireCollectibleInventory collectibles,
        int partCount, long appraisal) =>
        GetOwned(collectibles).Aggregate((Life: 1m, Attack: 1m), (value, entry) =>
        {
            var bonus = entry.Behavior.GetPlayerBonuses(partCount, appraisal);
            return (value.Life + bonus.Life, value.Attack + bonus.Attack);
        });

    internal static int FirstTurnDrawPenalty(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetFirstTurnDrawPenalty());

    internal static int MaxEnergyBonus(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetMaxEnergyBonus());

    internal static int EnergyCostDiscount(BlackFlowSpireEngineInventory inventory) =>
        GetOwned(inventory.Collectibles).Sum(entry => entry.Behavior.GetEnergyCostDiscount(inventory));

    internal static bool ShufflesCardCosts(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Any(entry => entry.Behavior.ShufflesCardCosts);

    internal static int OtherBondStacks(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetOtherBondStacks());

    internal static int DeploymentBuffer(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetDeploymentBuffer());

    internal static (int Buffer, decimal AttackBonus) AllyTargetCardBonus(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Select(entry => entry.Behavior.AllyTargetCardBonus)
            .Aggregate((Buffer: 0, AttackBonus: 0m), (total, bonus) => (total.Buffer + bonus.Buffer, total.AttackBonus + bonus.AttackBonus));

    internal static bool StunsOnKnockdown(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Any(entry => entry.Behavior.StunsOnKnockdown);

    internal static decimal AllyTurnHealingFraction(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetAllyTurnHealingFraction());

    internal static decimal KillHealingFraction(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetKillHealingFraction());

    internal static IEnumerable<(int Turns, decimal LifeFraction)> UnhurtTurnBlocks(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Select(entry => entry.Behavior.UnhurtTurnBlock).Where(effect => effect.Turns > 0);

    internal static IEnumerable<(int ThresholdPercent, decimal LifeFraction)> LowLifeTurnBlocks(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Select(entry => entry.Behavior.LowLifeTurnBlock).Where(effect => effect.ThresholdPercent > 0);

    internal static decimal GoldSpeedBonus(BlackFlowSpireCollectibleInventory collectibles, int originium) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetGoldSpeedBonus(originium));

    internal static decimal LowLifeAllyAttackBonusPerAlly(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetLowLifeAllyAttackBonusPerAlly());

    internal static decimal HighLifeAllyDefenseBonusPerAlly(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetHighLifeAllyDefenseBonusPerAlly());

    internal static decimal BlockedAllyAttackBonus(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetBlockedAllyAttackBonus());

    internal static decimal SpecialEnemyLifeMultiplier(BlackFlowSpireCollectibleInventory collectibles, BlackFlowSpireSpecialEncounter encounter) =>
        GetOwned(collectibles).Aggregate(1m, (value, entry) => value * entry.Behavior.GetSpecialEnemyLifeMultiplier(encounter));

    internal static decimal EmployDeploymentMultiplier(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Aggregate(1m, (value, entry) => value * entry.Behavior.GetEmployDeploymentMultiplier());

    internal static decimal BattleGold(BlackFlowSpireCollectibleInventory collectibles, decimal amount) =>
        GetOwned(collectibles).Aggregate(amount, (value, entry) => entry.Behavior.ModifyBattleGold(value));

    internal static decimal ShopPrice(BlackFlowSpireCollectibleInventory collectibles, decimal price) =>
        GetOwned(collectibles).Aggregate(price, (value, entry) => entry.Behavior.ModifyShopPrice(value));

    internal static int EmployHirePrice(BlackFlowSpireCollectibleInventory collectibles, int price) =>
        GetOwned(collectibles).Aggregate(price, (value, entry) => entry.Behavior.ModifyEmployHirePrice(value));

    internal static int WishOfferBonus(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetWishOfferBonus());

    internal static int FloorEntryRelics(BlackFlowSpireCollectibleInventory collectibles, BlackFlowSpireMap map) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetFloorEntryRelics(map, collectibles));

    internal static bool ReentersFloor(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Any(entry => entry.Behavior.CanReenterFloor(collectibles));

    internal static BlackFlowSpireGenerationOptions ModifyGenerationOptions(BlackFlowSpireCollectibleInventory collectibles,
        BlackFlowSpireGenerationOptions options) =>
        GetOwned(collectibles).Aggregate(options, (value, entry) => entry.Behavior.ModifyGenerationOptions(value));

    internal static bool MakesLastPartUseFree(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Any(entry => entry.Behavior.MakesLastPartUseFree);

    internal static void OnProcessedPartExhausted(BlackFlowSpireEngineInventory inventory, BlackFlowSpireMap map,
        BlackFlowSpireProcessedPart part, int stepsTaken)
    {
        foreach (var (_, behavior) in GetOwned(inventory.Collectibles))
            behavior.OnProcessedPartExhausted(inventory, map, part, stepsTaken);
    }

    internal static bool ReimbursesPartDiscard(BlackFlowSpireCollectibleInventory collectibles) =>
        GetOwned(collectibles).Any(entry => entry.Behavior.ReimbursesPartDiscard);

    internal static int PartDiscardGold(BlackFlowSpireCollectibleInventory collectibles, int saleGold) =>
        GetOwned(collectibles).Sum(entry => entry.Behavior.GetPartDiscardGold(saleGold));
}
