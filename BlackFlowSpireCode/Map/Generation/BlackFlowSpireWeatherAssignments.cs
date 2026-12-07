using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Weather;

namespace BlackFlowSpire.Map.Generation;

public static class BlackFlowSpireWeatherAssignments
{
    public static void Populate(BlackFlowSpireMap map)
    {
        var random = new StableRandom(map.Seed, map.ActIndex, "weather");
        var hasPractopia = random.Next(100) < map.Options.PractopiaChancePercent;
        var hasUtopia = random.Next(100) < map.Options.UtopiaChancePercent;
        var variations = BlackFlowSpireWeatherCatalog.AllVariations;
        var variation = variations[random.Next(variations.Count)];
        if (hasUtopia) BlackFlowSpireWeatherRules.SetVariation(map, variation.Id);
        if (!hasPractopia) return;

        var level = Math.Clamp(map.ActIndex + 1, 1, 3);
        var mainChoices = BlackFlowSpireWeatherCatalog.MainWeathersForLevel(level);
        var main = mainChoices[random.Next(mainChoices.Count)];
        var hasSub = random.Next(100) < map.Options.PractopiaSubWeatherChancePercent;
        var subChoices = BlackFlowSpireWeatherCatalog.AllSubWeathers.Where(candidate => candidate.IsPositive == main.IsPositive).ToArray();
        var sub = subChoices[random.Next(subChoices.Length)];
        BlackFlowSpireWeatherRules.ApplyWeather(map, main, hasSub ? sub : null, random);
    }
}
