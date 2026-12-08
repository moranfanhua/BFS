using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Topia;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration;

internal static class BlackFlowSpireTopiaCombat
{
    internal static BlackFlowSpireMap? ActiveMap(ICombatState? combat) =>
        BlackFlowSpireGenerationService.GetActiveMap(combat?.RunState as RunState);

    internal static int SkillDiscount(ICombatState? combat, CardModel card) =>
        card.Type == CardType.Skill && ActiveMap(combat) is { Utopias.Count: > 0 } map
            ? BlackFlowSpireTopiaRules.SkillCostDiscount(map) : 0;

    internal static decimal EnemyStatMultiplier(RunState run, BlackFlowSpireMap map) =>
        BlackFlowSpireTopiaRules.EnemyStatMultiplier(map,
            (BlackFlowSpireTeam.Owner(run)?.Gold ?? 0) / BlackFlowSpirePartService.GoldPerOriginium);

    internal static int FindDeckIndex(Player player, CardModel? deckCard)
    {
        if (deckCard == null) return -1;
        for (var index = 0; index < player.Deck.Cards.Count; index++)
            if (ReferenceEquals(player.Deck.Cards[index], deckCard)) return index;
        return -1;
    }

    internal static void UpdateLockIndexes(CardModel card, int index, bool removed)
    {
        if (index < 0 || card.Owner is not { RunState: RunState run } owner
            || BlackFlowSpireGenerationService.GetActiveMap(run) is not { } map
            || !BlackFlowSpireGenerationService.TeamData(run).Progress.TryGetValue(map.ActIndex, out var progress)) return;
        if (BlackFlowSpireTopiaRules.UpdateLockedDeckIndexes(progress, owner.NetId, index, removed))
            BlackFlowSpireGenerationService.MarkChanged(run, map, progress);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyEnergyCostInCombat))]
internal static class BlackFlowSpireTopiaSkillCostPatch
{
    private static void Postfix(ICombatState combatState, CardModel card, decimal originalCost, ref decimal __result)
    {
        if (originalCost >= 0m && BlackFlowSpireTopiaCombat.SkillDiscount(combatState, card) is > 0 and var discount)
            __result = Math.Max(0m, __result - discount);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardPlayed))]
internal static class BlackFlowSpireTopiaHandCyclePatch
{
    private static void Postfix(ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay, ref Task __result)
    {
        if (cardPlay.Card.Type != CardType.Skill || combatState.RunState is not RunState run
            || BlackFlowSpireTopiaCombat.ActiveMap(combatState) is not { Utopias.Count: > 0 } map
            || !BlackFlowSpireTopiaRules.CyclesHandOnSkillPlay(map)) return;
        __result = HarmonyAsyncTaskBridge.After(__result, async () =>
        {
            var player = cardPlay.Card.Owner;
            if (!CombatManager.Instance.IsInProgress || !player.Creature.IsAlive
                || player.PlayerCombatState?.Hand.Cards is not { Count: > 0 } hand) return;
            var discarded = hand[run.Rng.CombatCardSelection.NextInt(hand.Count)];
            await CardCmd.Discard(choiceContext, discarded);
            await CardPileCmd.Draw(choiceContext, player);
        });
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnEnd))]
internal static class BlackFlowSpireTopiaLifeLossPatch
{
    private static void Postfix(ICombatState combatState, CombatSide side, ref Task __result)
    {
        if (side != CombatSide.Player || BlackFlowSpireTopiaCombat.ActiveMap(combatState) is not { Utopias.Count: > 0 } map
            || BlackFlowSpireTopiaRules.EndTurnLifeLossFraction(map) is not (> 0m and var fraction)) return;
        __result = HarmonyAsyncTaskBridge.After(__result, async () =>
        {
            if (!CombatManager.Instance.IsInProgress) return;
            var context = new ThrowingPlayerChoiceContext();
            foreach (var creature in combatState.Allies.Concat(combatState.Enemies).Where(creature => creature.IsAlive).ToArray())
            {
                if (!creature.IsAlive) continue;
                var loss = Math.Max(1, (int)Math.Ceiling(creature.MaxHp * fraction));
                await CreatureCmd.Damage(context, creature, loss, ValueProp.Unblockable | ValueProp.Unpowered,
                    dealer: null, cardSource: null, cardPlay: null);
            }
        });
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterDeath))]
internal static class BlackFlowSpireTopiaDeathSpeedPatch
{
    private static void Postfix(ICombatState? combatState, Creature creature, ref Task __result)
    {
        if (creature.Side == CombatSide.Player && combatState is CombatState combat)
            __result = HarmonyAsyncTaskBridge.After(__result, () => BlackFlowSpireSpeedRuntime.RefreshTopiaSpeed(combat));
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterSideTurnStart))]
internal static class BlackFlowSpireTopiaTurnSpeedPatch
{
    private static void Postfix(ICombatState combatState, ref Task __result)
    {
        if (combatState is CombatState combat)
            __result = HarmonyAsyncTaskBridge.After(__result, () => BlackFlowSpireSpeedRuntime.RefreshTopiaSpeed(combat));
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCreatureAddedToCombat))]
internal static class BlackFlowSpireTopiaSummonSpeedPatch
{
    private static void Postfix(ICombatState combatState, Creature creature, ref Task __result)
    {
        if (creature.Side == CombatSide.Player && combatState is CombatState combat)
            __result = HarmonyAsyncTaskBridge.After(__result, () => BlackFlowSpireSpeedRuntime.RefreshTopiaSpeed(combat));
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
internal static class BlackFlowSpireTopiaRecordLocksPatch
{
    private static void Postfix(IRunState runState, ICombatState? combatState)
    {
        if (runState is not RunState run || combatState == null
            || BlackFlowSpireTopiaCombat.ActiveMap(combatState) is not { Utopias.Count: > 0 } map
            || BlackFlowSpireTopiaRules.PlayedCardLockChancePercent(map) <= 0) return;
        var progress = BlackFlowSpireGenerationService.GetProgress(run);
        // The native history also includes finishing blows and is cleared immediately after this hook.
        var plays = CombatManager.Instance.History.CardPlaysStarted.ToLookup(entry => entry.Actor.Player);
        var changed = false;
        foreach (var player in combatState.Players)
        {
            var indexes = plays[player].Select(entry => BlackFlowSpireTopiaCombat.FindDeckIndex(player, entry.CardPlay.Card.DeckVersion));
            var rolled = BlackFlowSpireTopiaRules.RollLockedDeckIndexes(map, progress, player.NetId, indexes);
            if (rolled.Count == 0) continue;
            var previous = progress.UtopiaLockedDeckIndexes.GetValueOrDefault(player.NetId) ?? [];
            var combined = previous.Union(rolled).Order().ToList();
            if (combined.Count == previous.Count) continue;
            progress.UtopiaLockedDeckIndexes[player.NetId] = combined;
            changed = true;
        }
        if (changed) BlackFlowSpireGenerationService.MarkChanged(run, map, progress);
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
internal static class BlackFlowSpireTopiaApplyLocksPatch
{
    private static void Postfix(IRunState runState, ICombatState? combatState, ref Task __result)
    {
        if (runState is not RunState run || combatState == null
            || BlackFlowSpireTopiaCombat.ActiveMap(combatState) is not { Utopias.Count: > 0 } map
            || BlackFlowSpireTopiaRules.PlayedCardLockChancePercent(map) <= 0) return;
        var locked = BlackFlowSpireGenerationService.GetProgress(run).UtopiaLockedDeckIndexes;
        if (locked.Count == 0) return;
        __result = HarmonyAsyncTaskBridge.After(__result, async () =>
        {
            foreach (var player in combatState.Players)
            {
                if (!locked.TryGetValue(player.NetId, out var indexes) || player.PlayerCombatState is not { } piles) continue;
                var cards = piles.AllCards.Where(card => indexes.Contains(BlackFlowSpireTopiaCombat.FindDeckIndex(player, card.DeckVersion))).ToArray();
                await CardPileCmd.RemoveFromCombat(cards, skipVisuals: true);
            }
        });
    }
}

// Deck edits between combats shift the saved indexes. Combat piles are separate
// and removing a locked combat copy does not update the floor's locks.
[HarmonyPatch(typeof(CardPile), nameof(CardPile.RemoveInternal))]
internal static class BlackFlowSpireTopiaDeckRemovalPatch
{
    private static void Prefix(CardPile __instance, CardModel card, out int __state) =>
        __state = __instance.Type == PileType.Deck && card.Owner is { } owner
            ? BlackFlowSpireTopiaCombat.FindDeckIndex(owner, card) : -1;

    private static void Postfix(CardModel card, int __state) =>
        BlackFlowSpireTopiaCombat.UpdateLockIndexes(card, __state, removed: true);
}

[HarmonyPatch(typeof(CardPile), nameof(CardPile.AddInternal))]
internal static class BlackFlowSpireTopiaDeckInsertionPatch
{
    private static void Postfix(CardPile __instance, CardModel card, int index)
    {
        if (__instance.Type == PileType.Deck) BlackFlowSpireTopiaCombat.UpdateLockIndexes(card, index, removed: false);
    }
}
