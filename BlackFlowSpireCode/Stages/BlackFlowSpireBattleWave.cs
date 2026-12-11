using BlackFlowSpire.Map.Models;

namespace BlackFlowSpire.Stages;

/// <summary>A group of reinforcements in authored spawn order.</summary>
public sealed record BlackFlowSpireBattleWave(
    IReadOnlyList<BlackFlowSpireEnemySlot> Enemies, int EarliestRound = 0, bool WaitForClear = true, string? Signal = null)
{
    internal bool IsReady(int round, bool battlefieldClear, IReadOnlySet<string> signals) =>
        round >= EarliestRound && (!WaitForClear || battlefieldClear) && (Signal == null || signals.Contains(Signal));

    internal void Validate()
    {
        if (EarliestRound < 0 || (Signal != null && string.IsNullOrWhiteSpace(Signal)) || Enemies == null || Enemies.Count == 0
            || Enemies.Any(enemy => enemy == null || string.IsNullOrWhiteSpace(enemy.MonsterId)
                || (enemy.Slot != null && string.IsNullOrWhiteSpace(enemy.Slot))))
            throw new InvalidDataException("Invalid stage reinforcement wave.");
        var namedSlots = Enemies.Select(enemy => enemy.Slot).OfType<string>().ToArray();
        if (namedSlots.Distinct(StringComparer.Ordinal).Count() != namedSlots.Length)
            throw new InvalidDataException("A reinforcement wave cannot spawn two enemies in the same named slot.");
    }

    internal BlackFlowSpireBattleWave Copy() => this with { Enemies = Array.AsReadOnly(Enemies.ToArray()) };

    internal IReadOnlyList<BlackFlowSpireEnemySlot>? PlaceInSlots(IReadOnlyList<string> slots, IEnumerable<string> occupiedSlots)
    {
        var occupied = occupiedSlots.ToHashSet(StringComparer.Ordinal);
        var reserved = Enemies.Select(enemy => enemy.Slot).OfType<string>().ToHashSet(StringComparer.Ordinal);
        if (reserved.Overlaps(occupied)) return null;
        var free = slots.Where(slot => !occupied.Contains(slot) && !reserved.Contains(slot)).ToArray();
        if (free.Length < Enemies.Count - reserved.Count) return null;
        var next = 0;
        return Enemies.Select(enemy => enemy.Slot == null ? enemy with { Slot = free[next++] } : enemy).ToArray();
    }
}
