using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Map.Generation;

public static class BlackFlowSpireTopiaAssignments
{
    public static void Populate(BlackFlowSpireMap map)
    {
        if (!map.Options.AssignTopia) return;

        // Retain the original stream so existing seeds still select the same assignments.
        var random = new StableRandom(map.Seed, map.ActIndex, "weather");
        var hasPractopia = random.Next(100) < map.Options.PractopiaChancePercent;
        if (map.Options.IsPortalMap)
        {
            var chance = random.Next(100);
            var pool = BlackFlowSpireTopiaRegistry.AllUtopiaBehaviors
                .Where(behavior => behavior.IsEligibleForRandomPool(map.Options.IsMultiplayer)).ToArray();
            var selected = random.Next(Math.Max(1, pool.Length));
            if (chance < map.Options.UtopiaChancePercent && pool.Length > 0)
                BlackFlowSpireTopiaRules.SetUtopia(map, pool[selected].Id);
        }
        else if (hasPractopia)
        {
            // Keep the Practopia draw at its existing position in the weather stream.
            random.Next(1);
            random.Next(1);
        }
        if (!hasPractopia) return;

        var level = Math.Clamp(map.ActIndex + 1, 1, 3);
        var mainChoices = BlackFlowSpireTopiaCatalog.PractopiasForLevel(level);
        var main = mainChoices[random.Next(mainChoices.Count)];
        var hasSub = random.Next(100) < map.Options.SubPractopiaChancePercent;
        var subChoices = BlackFlowSpireTopiaCatalog.AllSubPractopias.Where(candidate => candidate.IsPositive == main.IsPositive).ToArray();
        var sub = subChoices[random.Next(subChoices.Length)];
        BlackFlowSpireTopiaRules.ApplyTopia(map, main, hasSub ? sub : null, random);
    }
}
