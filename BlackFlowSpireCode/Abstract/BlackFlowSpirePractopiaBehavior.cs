namespace BlackFlowSpire.Topia;

public abstract class BlackFlowSpirePractopiaBehavior : BlackFlowSpireTopiaBehavior
{
    public abstract string Type { get; }
    public override string EffectId => Type;
    public virtual string IconId => Type;
    public virtual string IconBigId => Type;
    public virtual bool IsPositive => false;

    public virtual IReadOnlyList<BlackFlowSpirePractopiaDefinition> BuildDefinitions()
    {
        const string suffixes = "abc";
        var definitions = new BlackFlowSpirePractopiaDefinition[suffixes.Length];
        for (var i = 0; i < suffixes.Length; i++)
        {
            var id = $"{Type}_{suffixes[i]}";
            var key = $"WEATHER.MAIN.{id}";
            definitions[i] = new(id, Type, IconId, IconBigId, IsPositive, i + 1,
                $"{key}.name", $"{key}.level_name", $"{key}.function_desc", $"{key}.desc");
        }
        return definitions;
    }
}
