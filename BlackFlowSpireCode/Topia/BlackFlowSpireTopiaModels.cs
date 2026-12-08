namespace BlackFlowSpire.Topia;

public enum BlackFlowSpireTopiaPositiveKind { None, Good, Bad }

public enum BlackFlowSpireUtopiaCategory { None, Map, Res, Bat }

public sealed record BlackFlowSpirePractopiaDefinition(string Id, string Type, string IconId, string IconBigId,
    bool IsPositive, int Level, string NameKey, string LevelNameKey, string FunctionDescKey, string DescKey);

public sealed record BlackFlowSpireSubPractopiaDefinition(string Id, string Type, string IconId, bool IsPositive,
    string NameKey, string FunctionDescKey, string DescKey);

public sealed record BlackFlowSpireUtopiaDefinition(string Id, BlackFlowSpireUtopiaCategory Category, string IconId,
    string OuterNameKey, string InnerNameKey, string FunctionDescKey, string DescKey);

public sealed class BlackFlowSpireTopiaState
{
    public string PractopiaId { get; set; } = "";
    public string? SubPractopiaId { get; set; }
    public int? EyeNodeId { get; set; }
    public List<int> AffectedNodeIds { get; set; } = [];
    public int TopiaStep { get; set; }
    public bool Cleared { get; set; }
}

public sealed record BlackFlowSpireTopiaClearNotice(string PractopiaId, string? SubPractopiaId);

public readonly record struct BlackFlowSpireTopiaAreaTile(int GridX, int GridY, int Mask);
