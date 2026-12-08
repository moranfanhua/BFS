namespace BlackFlowSpire.Topia;

public abstract class BlackFlowSpireSubPractopiaBehavior : BlackFlowSpireTopiaBehavior
{
    public abstract string Id { get; }
    public override string EffectId => Id;
    public virtual string Type => Id;
    public virtual string IconId => Id;
    public virtual bool IsPositive => false;

    public BlackFlowSpireSubPractopiaDefinition ToDefinition()
    {
        var key = $"WEATHER.SUB.{Id}";
        return new(Id, Type, IconId, IsPositive, $"{key}.name", $"{key}.function_desc", $"{key}.desc");
    }
}
