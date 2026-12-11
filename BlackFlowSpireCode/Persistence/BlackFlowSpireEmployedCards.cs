using System.Text.Json;

namespace BlackFlowSpire.Persistence;

public sealed record BlackFlowSpireEmployedCard(long Id, JsonElement Card);

public sealed class BlackFlowSpireEmployedCards
{
    public long LastId { get; set; }
    public List<BlackFlowSpireEmployedCard> Cards { get; set; } = [];

    internal BlackFlowSpireEmployedCard Add(JsonElement card)
    {
        var entry = new BlackFlowSpireEmployedCard(checked(++LastId), card);
        Cards.Add(entry);
        return entry;
    }

    internal int Remove(IReadOnlyCollection<long> ids)
    {
        var lookup = ids.ToHashSet();
        return Cards.RemoveAll(card => lookup.Contains(card.Id));
    }
}
