using System.Text.Json;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Shop;
using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BlackFlowSpire.Integration;

internal static class BlackFlowSpireStashedTicketService
{
    internal static IReadOnlyList<BlackFlowSpireStashedTicket> For(RunState state, ulong player) =>
        BlackFlowSpireGenerationService.TeamData(state).StashedTickets.GetValueOrDefault(player)?.Tickets ?? [];

    internal static ulong? EventPlayer(RunState state) => BlackFlowSpireTeam.IsOnline
        ? BlackFlowSpireGenerationService.TeamData(state).Turn.PlayerId : LocalContext.GetMe(state)?.NetId;

    internal static bool HasEventTickets(RunState state) => EventPlayer(state) is { } id && For(state, id).Count > 0;

    internal static bool TryStash(RunState state, Player player, BlackFlowSpireShopOfferKind kind, RoomType roomType,
        (int Index, List<CardCreationResult> Cards)? opened)
    {
        var players = BlackFlowSpireGenerationService.TeamData(state).StashedTickets;
        if (!players.TryGetValue(player.NetId, out var stash))
            players.Add(player.NetId, stash = new());
        if (stash.Tickets.Count >= BlackFlowSpireStashedTickets.Capacity) return false;
        var cards = opened?.Cards.Select(candidate => BlackFlowSpireGenerationService.CaptureExpeditionCard(candidate.Card)).ToArray() ?? [];
        if (!stash.TryAdd(kind, roomType, opened?.Index, cards)) return false;
        // A remote player's reward may finish after the host has already opened the map.
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        if (BlackFlowSpireTeam.IsHost && NMapScreen.Instance is { IsOpen: true } mapScreen
            && !BlackFlowSpireMapUi.IsInspection(mapScreen)
            && BlackFlowSpireGenerationService.GetProgress(state).PendingNodeId == null)
        {
            BlackFlowSpireTeam.Publish(state);
            TaskHelper.RunSafely(SaveManager.Instance.SaveRun(null));
        }
        return true;
    }

    internal static Task<bool> OpenForPlayer(RunState state, Player player, long ticket, int option) =>
        ApplyChoice(state, player, ticket, option, redeem: false);

    internal static Task<bool> RedeemForPlayer(RunState state, Player player, long ticket, int index) =>
        ApplyChoice(state, player, ticket, index, redeem: true);

    private static async Task<bool> ApplyChoice(RunState state, Player player, long ticket, int value, bool redeem)
    {
        if (!BlackFlowSpireTeam.CanTravel(state)) return false;
        if (BlackFlowSpireTeam.IsOnline)
            return await BlackFlowSpireTeam.Operate(state, redeem ? BlackFlowSpireTeamAction.RedeemStashedTicket
                : BlackFlowSpireTeamAction.OpenStashedTicket, value, ticket: ticket);
        var success = redeem ? await Redeem(state, player.NetId, ticket, value) : Open(state, player.NetId, ticket, value);
        if (success) await SaveManager.Instance.SaveRun(null);
        return success;
    }

    internal static bool Open(RunState state, ulong playerId, long id, int option)
    {
        if (option < 0 || option >= BlackFlowSpireBattleCardPackReward.Choices.Length
            || !TryGetEvent(state, playerId, out _) || state.Players.FirstOrDefault(p => p.NetId == playerId) is not { } player)
            return false;
        var tickets = BlackFlowSpireGenerationService.TeamData(state).StashedTickets.GetValueOrDefault(playerId)?.Tickets;
        var index = tickets?.FindIndex(ticket => ticket.Id == id) ?? -1;
        if (index < 0 || tickets![index] is not { OpenedOption: null } ticket) return false;
        var (rarity, cost) = BlackFlowSpireBattleCardPackReward.Choices[option];
        if (BlackFlowSpireGenerationService.GetHopeStatus(state, playerId).Balance < cost) return false;
        var options = BlackFlowSpireCardPack.CreateBattleOptions(player, ticket.Kind, ticket.RoomType);
        var drawn = BlackFlowSpireCardPack.Draw(player, options, rarity);
        if (drawn.Count == 0) return false;
        JsonElement[] cards;
        try { cards = drawn.Select(candidate => BlackFlowSpireGenerationService.CaptureExpeditionCard(candidate.Card)).ToArray(); }
        finally
        {
            foreach (var candidate in drawn) state.RemoveCard(candidate.Card);
        }
        if (!BlackFlowSpireGenerationService.TryChangeHope(state, playerId, -cost, replicated: true)) return false;
        tickets[index] = ticket with { OpenedOption = option, Cards = cards };
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        return true;
    }

    internal static async Task<bool> Redeem(RunState state, ulong playerId, long id, int index)
    {
        if (!TryGetEvent(state, playerId, out var rest) || state.Players.FirstOrDefault(p => p.NetId == playerId) is not { } player)
            return false;
        var tickets = BlackFlowSpireGenerationService.TeamData(state).StashedTickets.GetValueOrDefault(playerId)?.Tickets;
        var ticket = tickets?.Find(item => item.Id == id);
        if (ticket == null || index < 0 || index >= ticket.Cards.Length) return false;
        var card = state.LoadCard(ReadCard(ticket.Cards[index]), player);
        var result = await CardPileCmd.Add(card, PileType.Deck);
        if (result.success)
            state.CurrentMapPointHistoryEntry?.GetEntry(playerId).CardChoices.Add(new CardChoiceHistoryEntry(result.cardAdded, wasPicked: true));
        else
            state.RemoveCard(card); // A native replacement benefit can already have been granted.
        tickets!.Remove(ticket);
        if (rest) BlackFlowSpireGenerationService.GetProgress(state).RestChoice = BlackFlowSpireRestChoice.StashedTicket;
        BlackFlowSpireGenerationService.SaveTeamChange(state);
        return true;
    }

    internal static SerializableCard ReadCard(JsonElement saved) =>
        saved.Deserialize<SerializableCard>(JsonSerializationUtility.Options) ?? throw new InvalidDataException("Missing stashed ticket card.");

    private static bool TryGetEvent(RunState state, ulong player, out bool rest)
    {
        rest = false;
        if (!BlackFlowSpireGenerationService.IsEnabled(state) || state.CurrentRoom is not MapRoom || EventPlayer(state) != player)
            return false;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        rest = !progress.RestChoice.HasValue && BlackFlowSpireRestRules.IsPending(map, progress);
        return rest || map.GetNode(map.PositionNodeId).Content == BlackFlowSpireNodeContent.Final
            && BlackFlowSpireFloorExitRules.IsPending(map, progress);
    }
}
