namespace BlackFlowSpire.Map.Weather;

public enum BlackFlowSpireWeatherPositiveKind { None, Good, Bad }

public enum BlackFlowSpireVariationCategory { None, Map, Res, Bat }

public sealed record BlackFlowSpireMainWeatherDefinition(string Id, string Type, string IconId, string IconBigId,
    bool IsPositive, int Level, string NameKey, string LevelNameKey, string FunctionDescKey, string DescKey);

public sealed record BlackFlowSpireSubWeatherDefinition(string Id, string Type, string IconId, bool IsPositive,
    string NameKey, string FunctionDescKey, string DescKey);

public sealed record BlackFlowSpireVariationDefinition(string Id, BlackFlowSpireVariationCategory Category, string IconId,
    string OuterNameKey, string InnerNameKey, string FunctionDescKey, string DescKey);

public sealed class BlackFlowSpireWeatherState
{
    public string MainWeatherId { get; set; } = "";
    public string? SubWeatherId { get; set; }
    public int? EyeNodeId { get; set; }
    public List<int> AffectedNodeIds { get; set; } = [];
    public int WeatherStep { get; set; }
    public bool Cleared { get; set; }
}

public sealed record BlackFlowSpireWeatherClearNotice(string MainWeatherId, string? SubWeatherId);

public readonly record struct BlackFlowSpireWeatherAreaTile(int GridX, int GridY, int Mask);
