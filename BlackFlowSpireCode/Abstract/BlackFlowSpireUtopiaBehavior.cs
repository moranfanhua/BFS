namespace BlackFlowSpire.Topia;

public abstract class BlackFlowSpireUtopiaBehavior : BlackFlowSpireTopiaBehavior
{
    public abstract string Id { get; }
    public override string EffectId => Id;
    public abstract BlackFlowSpireUtopiaCategory Category { get; }
    public virtual string IconId => Id;

    public BlackFlowSpireUtopiaDefinition ToDefinition()
    {
        var key = $"WEATHER.VARIATION.{Id}";
        return new(Id, Category, IconId, $"{key}.outer_name", $"{key}.inner_name", $"{key}.function_desc", $"{key}.desc");
    }
}
