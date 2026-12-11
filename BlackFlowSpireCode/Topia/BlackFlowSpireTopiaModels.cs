using BlackFlowSpire.Parts;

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

public readonly record struct BlackFlowSpireTopiaTransit(int OriginiumDelta, int ShieldDelta, int LifeDelta, int NaturalAppraisalDelta)
{
    internal BlackFlowSpireTopiaTransit Add(BlackFlowSpireSubPractopiaBehavior sub) =>
        new(OriginiumDelta + sub.TransitOriginiumDelta, ShieldDelta + sub.TransitShieldDelta,
            LifeDelta + sub.TransitLifeDelta, NaturalAppraisalDelta + sub.TransitNaturalAppraisalDelta);

    internal int GoldLoss(int gold, int goldPerOriginium) =>
        (int)Math.Clamp(-(long)OriginiumDelta * goldPerOriginium, 0, gold);

    internal (int Life, int Shield) Apply(int life, int shield, BlackFlowSpireEngineInventory inventory)
    {
        if (NaturalAppraisalDelta != 0)
            foreach (var part in inventory.NaturalParts) part.Adjust(NaturalAppraisalDelta);
        return (LifeDelta == 0 ? life : Math.Max(1, life + LifeDelta), Math.Max(0, shield + ShieldDelta));
    }
}

public readonly record struct BlackFlowSpireTopiaAreaTile(int GridX, int GridY, int Mask);
