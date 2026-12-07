using System.Runtime.CompilerServices;
using System.Text.Json;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Utils.HarmonyIl;

namespace BlackFlowSpire.Integration;

internal static class BlackFlowSpireEmployCombatRuntime
{
    private static readonly ConditionalWeakTable<CombatState, Dictionary<ulong, long[]>> ActiveDeployments = new();

    internal static bool HasDeployment(ICombatState combat, Creature creature) =>
        creature.Player is { } player && combat is CombatState state
        && ActiveDeployments.TryGetValue(state, out var deployed) && deployed.ContainsKey(player.NetId);

    internal static async Task DeployBeforeCombatStart(RunState run, CombatState combat)
    {
        if (!BlackFlowSpireGenerationService.IsEnabled(run) || CombatManager.Instance.IsEnding) return;

        var playersWithCards = new List<(Player Player, List<CardModel> Cards, Dictionary<CardModel, long> Ids)>();
        foreach (var player in run.Players)
        {
            var stored = BlackFlowSpireGenerationService.GetEmployedCards(run, player.NetId);
            if (stored.Count == 0) continue;

            var cards = new List<CardModel>(stored.Count);
            var ids = new Dictionary<CardModel, long>(ReferenceEqualityComparer.Instance);
            foreach (var entry in stored)
            {
                var card = LoadCard(run, player, entry);
                if (card == null) continue;
                if (LocalContext.IsMe(player)) SaveManager.Instance.MarkCardAsSeen(card);
                cards.Add(card);
                ids.Add(card, entry.Id);
            }
            if (cards.Count > 0) playersWithCards.Add((player, cards, ids));
        }

        if (playersWithCards.Count == 0) return;

        var selections = await Task.WhenAll(playersWithCards.Select(item => ChooseCards(item.Player, item.Cards)));
        if (CombatManager.Instance.IsEnding) return;

        var deployedByPlayer = new Dictionary<ulong, long[]>();
        for (var index = 0; index < playersWithCards.Count; index++)
        {
            var (player, _, ids) = playersWithCards[index];
            var chosen = selections[index];
            if (chosen.Count == 0) continue;

            var deployedIds = new List<long>(chosen.Count);
            foreach (var card in chosen)
            {
                combat.AddCard(card, player);
                if (ids.TryGetValue(card, out var id)) deployedIds.Add(id);
            }

            await CardPileCmd.AddGeneratedCardsToCombat(chosen, PileType.Draw, creator: null, CardPilePosition.Random);
            if (deployedIds.Count > 0) deployedByPlayer[player.NetId] = [.. deployedIds];
        }

        if (deployedByPlayer.Count > 0)
        {
            ActiveDeployments.Remove(combat);
            ActiveDeployments.Add(combat, deployedByPlayer);
            var multiplier = BlackFlowSpireCollectibleRules.EmployDeploymentMultiplier(BlackFlowSpireCollectibleService.GetInventory(run));
            if (multiplier != 1m)
                foreach (var (player, _, _) in playersWithCards)
                    if (HasDeployment(combat, player.Creature))
                        BlackFlowSpireCombatHealthRuntime.ApplyEmployLife(combat, player, multiplier);
        }
    }

    internal static void ConsumeAfterCombatEnd(RunState run, CombatState combat)
    {
        if (!BlackFlowSpireGenerationService.IsEnabled(run)) return;
        if (!ActiveDeployments.TryGetValue(combat, out var deployed)) return;
        ActiveDeployments.Remove(combat);

        foreach (var (playerId, ids) in deployed)
            BlackFlowSpireGenerationService.RemoveEmployedCards(run, playerId, ids);
    }

    internal static CardModel? LoadCard(RunState run, Player player, BlackFlowSpireEmployedCard entry)
    {
        try
        {
            var saved = entry.Card.Deserialize<SerializableCard>(JsonSerializationUtility.Options);
            return saved == null ? null : run.LoadCard(saved, player);
        }
        catch (Exception error)
        {
            Entry.Logger.Error($"[BlackFlowSpire] Failed to deserialize employed card #{entry.Id}: {error}");
            return null;
        }
    }

    private static async Task<List<CardModel>> ChooseCards(Player player, List<CardModel> cards)
    {
        var prompt = BlackFlowSpireLocalization.CreateLocString("UI.EMPLOY.deploy_prompt");
        var prefs = new CardSelectorPrefs(prompt, minCount: 0, maxCount: cards.Count)
        {
            RequireManualConfirmation = true
        };
        var selected = await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), cards, player, prefs);
        return selected.ToList();
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart))]
internal static class BlackFlowSpireBeforeCombatPatch
{
    private static void Postfix(IRunState runState, CombatState combatState, ref Task __result)
    {
        if (runState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run))
            __result = HarmonyAsyncTaskBridge.After(__result, async () =>
            {
                await BlackFlowSpireEmployCombatRuntime.DeployBeforeCombatStart(run, combatState);
                await BlackFlowSpireCollectibleCombatStart.Apply(run, combatState);
            });
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd))]
internal static class BlackFlowSpireEmployAfterCombatPatch
{
    private static void Postfix(IRunState runState, CombatState combatState, AbstractRoom room, ref Task __result)
    {
        if (runState is RunState run && BlackFlowSpireGenerationService.IsEnabled(run))
            __result = HarmonyAsyncTaskBridge.After(__result, () =>
            {
                BlackFlowSpireEmployCombatRuntime.ConsumeAfterCombatEnd(run, combatState);
                return Task.CompletedTask;
            });
    }
}
