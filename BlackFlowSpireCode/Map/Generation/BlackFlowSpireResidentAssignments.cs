using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Map.Generation;

internal static class BlackFlowSpireResidentAssignments
{
    public static void Populate(BlackFlowSpireMap map)
    {
        AssignStronghold(map);
        BlackFlowSpireResidentRules.Populate(map);
    }

    internal static void AssignStronghold(BlackFlowSpireMap map)
    {
        if (map.Nodes.Any(node => node.Content == BlackFlowSpireNodeContent.BattleSavage && !node.Completed)) return;
        var random = new StableRandom(map.Seed, map.ActIndex, "resident-stronghold/v1");
        var forced = BlackFlowSpireTopiaRules.ForcesResidentStronghold(map);
        if (random.Next(100) >= map.Options.ResidentStrongholdChancePercent && !forced) return;
        var eligible = map.Nodes.Where(node => node.Id != map.StartNodeId && node.Id != map.BossNodeId
            && !node.Visited && !node.Completed && node.Id != map.PositionNodeId && node.PairedNodeId == null)
            .OrderBy(node => node.Id).ToArray();
        var candidates = eligible.Where(node => node.Kind == BlackFlowSpireNodeKind.Empty
            || node.Content == BlackFlowSpireNodeContent.Event).ToArray();
        if (candidates.Length == 0 && forced)
            candidates = eligible;
        if (candidates.Length == 0) return;
        var stronghold = candidates[random.Next(candidates.Length)];
        stronghold.Kind = BlackFlowSpireNodeKind.Combat;
        stronghold.Content = BlackFlowSpireNodeContent.BattleSavage;
        stronghold.CombatSetup = null;
        stronghold.Details = null;
        stronghold.Repeatable = false;
        stronghold.CanPassThrough = false;
        stronghold.VantageActivated = false;
    }
}
