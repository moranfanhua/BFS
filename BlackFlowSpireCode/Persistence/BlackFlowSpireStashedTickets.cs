using System.Text.Json;
using BlackFlowSpire.Map.Parts;
using MegaCrit.Sts2.Core.Rooms;

namespace BlackFlowSpire.Persistence;

public sealed record BlackFlowSpireStashedTicket(long Id, BlackFlowSpireShopOfferKind Kind, RoomType RoomType,
    int? OpenedOption, JsonElement[] Cards);

public sealed class BlackFlowSpireStashedTickets
{
    internal const int Capacity = 3;
    public long LastId { get; set; }
    public List<BlackFlowSpireStashedTicket> Tickets { get; set; } = [];

    internal bool TryAdd(BlackFlowSpireShopOfferKind kind, RoomType roomType, int? openedOption, JsonElement[] cards)
    {
        if (Tickets.Count >= Capacity) return false;
        Tickets.Add(new(++LastId, kind, roomType, openedOption, cards));
        return true;
    }
}
