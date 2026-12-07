using Category = BlackFlowSpire.Map.Weather.BlackFlowSpireVariationCategory;

namespace BlackFlowSpire.Map.Weather;

public static class BlackFlowSpireWeatherCatalog
{
    // cn_roguelike_topic_table.json, modules.rogue_6.weather. Each main type shares both icons across its three levels.
    private static readonly (string Type, bool IsPositive)[] MainTypes =
    [
        ("rogue_6_weather_1", false), ("rogue_6_weather_2", false), ("rogue_6_weather_3", false),
        ("rogue_6_weather_4", false), ("rogue_6_weather_5", false), ("rogue_6_weather_6", false),
        ("rogue_6_weather_7", false), ("rogue_6_weather_8", true), ("rogue_6_weather_9", false),
        ("rogue_6_weather_10", false)
    ];

    public static IReadOnlyList<BlackFlowSpireMainWeatherDefinition> AllMainWeathers { get; } = Array.AsReadOnly(
        MainTypes.SelectMany(type => MainSeries(type.Type, type.IsPositive)).ToArray());

    public static IReadOnlyList<BlackFlowSpireSubWeatherDefinition> AllSubWeathers { get; } = Array.AsReadOnly<BlackFlowSpireSubWeatherDefinition>(
    [
        Sub("rogue_6_subweather_1", false), Sub("rogue_6_subweather_2", false),
        Sub("rogue_6_subweather_3", false), Sub("rogue_6_subweather_4", true)
    ]);

    // details.rogue_6.variationData
    public static IReadOnlyList<BlackFlowSpireVariationDefinition> AllVariations { get; } = Array.AsReadOnly<BlackFlowSpireVariationDefinition>(
    [
        Variation("variation_1", Category.Bat), Variation("variation_2", Category.Bat),
        Variation("variation_3", Category.Bat), Variation("variation_4", Category.Bat),
        Variation("variation_5", Category.Map), Variation("variation_6", Category.Map), Variation("variation_7", Category.Res),
        Variation("variation_8", Category.Map), Variation("variation_9", Category.Map)
    ]);

    private static readonly Dictionary<string, BlackFlowSpireMainWeatherDefinition> MainById =
        AllMainWeathers.ToDictionary(weather => weather.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, BlackFlowSpireSubWeatherDefinition> SubById =
        AllSubWeathers.ToDictionary(weather => weather.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, BlackFlowSpireVariationDefinition> VariationById =
        AllVariations.ToDictionary(variation => variation.Id, StringComparer.Ordinal);
    private static readonly Dictionary<int, IReadOnlyList<BlackFlowSpireMainWeatherDefinition>> MainByLevel =
        AllMainWeathers.GroupBy(weather => weather.Level).ToDictionary(group => group.Key,
            group => (IReadOnlyList<BlackFlowSpireMainWeatherDefinition>)Array.AsReadOnly(group.ToArray()));

    public static BlackFlowSpireMainWeatherDefinition? FindMain(string? id) => id == null ? null : MainById.GetValueOrDefault(id);
    public static BlackFlowSpireSubWeatherDefinition? FindSub(string? id) => id == null ? null : SubById.GetValueOrDefault(id);
    public static BlackFlowSpireVariationDefinition? FindVariation(string? id) => id == null ? null : VariationById.GetValueOrDefault(id);

    public static IReadOnlyList<BlackFlowSpireMainWeatherDefinition> MainWeathersForLevel(int level) =>
        MainByLevel.GetValueOrDefault(level) ?? [];

    private static IEnumerable<BlackFlowSpireMainWeatherDefinition> MainSeries(string type, bool isPositive)
    {
        const string suffixes = "abc";
        for (var i = 0; i < suffixes.Length; i++)
        {
            var id = $"{type}_{suffixes[i]}";
            var key = $"WEATHER.MAIN.{id}";
            yield return new(id, type, type, type, isPositive, i + 1, $"{key}.name", $"{key}.level_name", $"{key}.function_desc", $"{key}.desc");
        }
    }

    private static BlackFlowSpireSubWeatherDefinition Sub(string id, bool isPositive)
    {
        var key = $"WEATHER.SUB.{id}";
        return new(id, id, id, isPositive, $"{key}.name", $"{key}.function_desc", $"{key}.desc");
    }

    private static BlackFlowSpireVariationDefinition Variation(string id, BlackFlowSpireVariationCategory category)
    {
        var key = $"WEATHER.VARIATION.{id}";
        return new(id, category, id, $"{key}.outer_name", $"{key}.inner_name", $"{key}.function_desc", $"{key}.desc");
    }
}
