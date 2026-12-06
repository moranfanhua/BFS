using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Collectibles;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Shop;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Combat.HandSize;
using STS2RitsuLib.Combat.Healing;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration;

[RegisterSingleton]
internal sealed class BlackFlowSpireHandSizeModifier() : HookedSingletonModel(HookType.Combat), IMaxHandSizeModifier
{
    public int ModifyMaxHandSize(Player player, int currentMaxHandSize) =>
        CurrentRunState is RunState run && ReferenceEquals(player.RunState, run)
            ? currentMaxHandSize + BlackFlowSpireGenerationService.GetHandSizeBonus(run)
            : currentMaxHandSize;
}

internal sealed class BlackFlowSpireCollectibleHealing : IHealHookListener
{
    public decimal ModifyHealMultiplicative(HealContext context, decimal amount) =>
        context.CombatState != null && context.Creature.Side == CombatSide.Player
        && context.RunState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run)
            ? BlackFlowSpireCollectibleRules.Healing(BlackFlowSpireCollectibleService.GetInventory(run)) : 1m;
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterDeath))]
internal static class BlackFlowSpireCollectibleKnockdownStunPatch
{
    private static void Prefix(ICombatState? combatState, Creature creature, bool wasRemovalPrevented, out bool __state) =>
        __state = creature.IsPlayer && combatState is CombatState combat
            && BlackFlowSpireCombatHealthRuntime.TakeKnockdown(combat, creature) && !wasRemovalPrevented;

    private static void Postfix(IRunState runState, ICombatState? combatState, bool __state, ref Task __result)
    {
        if (__state && runState is RunState run && combatState != null)
            __result = HarmonyAsyncTaskBridge.After(__result, () => StunEnemy(run, combatState));
    }

    private static async Task StunEnemy(RunState run, ICombatState combat)
    {
        var target = run.Rng.CombatTargets.NextItem(combat.Enemies.Where(enemy => enemy.IsAlive
            && enemy.Monster is { MoveStateMachine.StateLog.Count: > 0, NextMove.CanTransitionAway: true }));
        if (target != null) await CreatureCmd.Stun(target);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnStart))]
internal static class BlackFlowSpireCollectibleTurnStartPatch
{
    private static void Postfix(ICombatState combatState, CombatSide side, ref Task __result)
    {
        if (side != CombatSide.Player || combatState.RunState is not RunState run
            || !BlackFlowSpireGenerationService.IsEnabled(run)) return;
        var collectibles = BlackFlowSpireCollectibleService.GetInventory(run);
        var healAllies = collectibles.Has(80);
        var flatHealing = BlackFlowSpireCollectibleRules.AllyTurnHealing(collectibles);
        var grantUnhurtBlock = collectibles.Has(120);
        var grantLowLifeBlock = collectibles.Has(124);
        if (healAllies || flatHealing > 0 || grantUnhurtBlock || grantLowLifeBlock)
            __result = HarmonyAsyncTaskBridge.After(__result,
                () => Apply(combatState, healAllies, flatHealing, grantUnhurtBlock, grantLowLifeBlock));
    }

    private static async Task Apply(ICombatState combat, bool healAllies, int flatHealing, bool grantUnhurtBlock,
        bool grantLowLifeBlock)
    {
        if (grantLowLifeBlock)
        {
            var injured = combat.Allies.Where(ally => ally.IsAlive && ally.CurrentHp * 10L < ally.MaxHp).ToArray();
            foreach (var ally in injured)
                await CreatureCmd.GainBlock(ally, ally.MaxHp, ValueProp.Unpowered, null);
        }
        if (grantUnhurtBlock && combat is CombatState state) await BlackFlowSpireCombatHealthRuntime.GrantUnhurtBlock(state);
        if (!healAllies && flatHealing == 0) return;
        foreach (var ally in combat.Allies.ToArray())
        {
            if (healAllies && ally.IsAlive && ally.CurrentHp < ally.MaxHp)
                await CreatureCmd.Heal(ally, ally.MaxHp * 0.02m);
            if (flatHealing > 0 && ally.IsAlive && ally.CurrentHp < ally.MaxHp)
                await CreatureCmd.Heal(ally, flatHealing);
        }
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyEnergyCostInCombat))]
internal static class BlackFlowSpireCollectibleCardCostPatch
{
    internal static int Discount(ICombatState? combat)
    {
        if (combat?.RunState is not RunState run || !BlackFlowSpireGenerationService.IsEnabled(run)) return 0;
        var inventory = BlackFlowSpireGenerationService.GetEngine(run);
        return (inventory.Collectibles.Has(123) ? 1 : 0)
            + (inventory.Collectibles.Has(200) && inventory.Capacity - inventory.TotalPartCount >= 4 ? 1 : 0);
    }

    private static void Postfix(ICombatState combatState, decimal originalCost, ref decimal __result)
    {
        if (originalCost >= 0m && Discount(combatState) is > 0 and var discount)
            __result = Math.Max(0m, __result - discount);
    }
}

[HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetAmountToSpend))]
internal static class BlackFlowSpireCollectibleXCostPatch
{
    private static void Postfix(CardEnergyCost __instance, CardModel ____card, ref int __result)
    {
        if (__instance.CostsX)
            __result = Math.Max(0, __result - BlackFlowSpireCollectibleCardCostPatch.Discount(____card.CombatState));
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterEnergySpent))]
internal static class BlackFlowSpireCollectibleXValuePatch
{
    private static void Prefix(ICombatState combatState, CardModel card, int amount)
    {
        if (!card.EnergyCost.CostsX || BlackFlowSpireCollectibleCardCostPatch.Discount(combatState) is not (> 0 and var discount))
            return;
        // For free plays after the discount, the remaining energy still caps the captured X.
        var refunded = Math.Min(discount, card.Owner.PlayerCombatState?.Energy ?? 0);
        card.EnergyCost.CapturedXValue = amount + refunded;
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterEnergyReset))]
internal static class BlackFlowSpireCollectibleFirstTurnEnergyPatch
{
    private static void Postfix(ICombatState combatState, Player player, ref Task __result)
    {
        if (player.PlayerCombatState?.TurnNumber != 1 || combatState.CurrentSide != CombatSide.Player
            || combatState.RunState is not RunState run || !BlackFlowSpireGenerationService.IsEnabled(run)) return;
        var bonus = BlackFlowSpireCollectibleRules.FirstTurnEnergy(BlackFlowSpireCollectibleService.GetInventory(run));
        if (bonus > 0)
            __result = HarmonyAsyncTaskBridge.After(__result, () => PlayerCmd.GainEnergy(bonus, player));
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyHandDraw))]
internal static class BlackFlowSpireSwordHammerDrawPatch
{
    private static void Postfix(ICombatState combatState, Player player, ref decimal __result)
    {
        if (player.PlayerCombatState?.TurnNumber == 1 && combatState.RunState is RunState run
            && BlackFlowSpireGenerationService.IsEnabled(run) && BlackFlowSpireCollectibleService.GetInventory(run).Has(112))
            __result = Math.Max(0m, __result - 2m);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMaxEnergy))]
internal static class BlackFlowSpireCoinStringEnergyPatch
{
    private static void Postfix(ICombatState combatState, ref decimal __result)
    {
        if (combatState.RunState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run)
            && BlackFlowSpireCollectibleService.GetInventory(run).Has(251))
            __result++;
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardPlayed))]
internal static class BlackFlowSpireCaninePlasmaPatch
{
    private static void Postfix(ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay, ref Task __result)
    {
        var card = cardPlay.Card;
        if (combatState is not CombatState combat || card.TargetType is not (TargetType.AnyPlayer or TargetType.AnyAlly)
            || cardPlay.Target is not { IsPlayer: true, IsAlive: true } target || target == card.Owner.Creature
            || target.Side != card.Owner.Creature.Side || combat.RunState is not RunState run
            || !BlackFlowSpireGenerationService.IsEnabled(run) || !BlackFlowSpireCollectibleService.GetInventory(run).Has(223))
            return;
        __result = HarmonyAsyncTaskBridge.After(__result, async () =>
        {
            if (target.IsAlive && BlackFlowSpireCombatHealthRuntime.TryGrantCanineAttack(combat, card.Owner, target))
                await PowerCmd.Apply<BufferPower>(choiceContext, target, 1, card.Owner.Creature, card);
        });
    }
}

internal static class BlackFlowSpireCollectibleCombatStart
{
    internal static async Task Apply(RunState run, CombatState combat)
    {
        if (CombatManager.Instance.IsEnding) return;
        var collectibles = BlackFlowSpireCollectibleService.GetInventory(run);
        if (collectibles.Has(123))
            await PowerCmd.Apply<BlackFlowSpireOtherBondPower>(new ThrowingPlayerChoiceContext(),
                combat.Players.Select(player => player.Creature), 3, null, null);
        if (!collectibles.Has(251)) return;

        // Deployment has finished, so the shared shuffle includes selected emergency aid cards.
        var cards = combat.Players.OrderBy(player => player.NetId).SelectMany(player => player.PlayerCombatState?.AllCards ?? [])
            .Where(card => !card.EnergyCost.CostsX && !card.Keywords.Contains(CardKeyword.Unplayable))
            .Select(card => (Card: card, Cost: card.EnergyCost.GetWithModifiers(CostModifiers.Local)))
            .Where(entry => entry.Cost >= 0).ToArray();
        if (cards.Length < 2) return;
        var costs = cards.Select(entry => entry.Cost).ToList().UnstableShuffle(run.Rng.Shuffle);
        for (var i = 0; i < cards.Length; i++)
        {
            cards[i].Card.EnergyCost.SetThisCombat(costs[i]);
            cards[i].Card.InvokeEnergyCostChanged();
        }
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterDamageGiven))]
internal static class BlackFlowSpireCollectibleKillHealingPatch
{
    private static void Postfix(ICombatState combatState, Creature? dealer, DamageResult results, ref Task __result)
    {
        if (dealer is { IsPlayer: true } && results.WasTargetKilled && results.Receiver.Side == CombatSide.Enemy
            && combatState.RunState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run)
            && BlackFlowSpireCollectibleService.GetInventory(run).Has(118))
            __result = HarmonyAsyncTaskBridge.After(__result, () => HealKiller(dealer, results.Receiver));
    }

    private static Task HealKiller(Creature dealer, Creature target) =>
        target.IsDead && dealer.IsAlive && dealer.CurrentHp < dealer.MaxHp
            ? CreatureCmd.Heal(dealer, dealer.MaxHp * 0.1m)
            : Task.CompletedTask;
}

[HarmonyPatch(typeof(CombatManager), "AfterCreatureAdded", new[] { typeof(Creature), typeof(CombatState) })]
internal static class BlackFlowSpireCollectibleBufferPatch
{
    private static void Postfix(Creature creature, CombatState state, ref Task __result)
    {
        if (creature.Side == CombatSide.Player && state.RunState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run)
            && BlackFlowSpireCollectibleService.GetInventory(run).Has(62))
            __result = HarmonyAsyncTaskBridge.After(__result,
                () => PowerCmd.Apply<BufferPower>(new ThrowingPlayerChoiceContext(), creature, 2, null, null));
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyRewards))]
internal static class BlackFlowSpireCollectibleCombatGoldPatch
{
    private static void Prefix(IRunState runState, Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (room is not CombatRoom || runState is not RunState run || !BlackFlowSpireGenerationService.IsEnabled(run)
            || !BlackFlowSpireCollectibleService.GetInventory(run).Has(25)) return;
        for (var index = 0; index < rewards.Count; index++)
            if (rewards[index] is GoldReward { Amount: > 0 } gold && !gold.ToSerializable().WasGoldStolenBack)
                rewards[index] = new GoldReward((int)Math.Ceiling(gold.Amount * 1.5m), player);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMerchantPrice))]
internal static class BlackFlowSpireCollectiblePricePatch
{
    private static void Postfix(IRunState runState, MerchantEntry entry, ref decimal __result)
    {
        if (entry is BlackFlowSpireShopPartEntry or BlackFlowSpireShopCollectibleEntry && runState is RunState run
            && BlackFlowSpireGenerationService.IsEnabled(run) && BlackFlowSpireCollectibleService.GetInventory(run).Has(194))
            __result /= 2m;
    }
}

[HarmonyPatch(typeof(Player), nameof(Player.Gold), MethodType.Setter)]
internal static class BlackFlowSpireCollectibleGoldSpeedPatch
{
    private static void Postfix(Player __instance)
    {
        if (__instance.Creature.CombatState is CombatState combat) BlackFlowSpireSpeedRuntime.RefreshGoldSpeed(combat);
    }
}
