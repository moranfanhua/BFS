namespace BlackFlowSpire.Topia;

public abstract class BlackFlowSpireSubPractopiaBehavior : BlackFlowSpireTopiaBehavior
{
    public abstract string Id { get; }
    public override string EffectId => Id;
    public virtual string Type => Id;
    public virtual string IconId => Id;
    public virtual bool IsPositive => false;
    public virtual int TransitOriginiumDelta => 0;
    public virtual int TransitShieldDelta => 0;
    public virtual int TransitLifeDelta => 0;
    public virtual int TransitNaturalAppraisalDelta => 0;

    public BlackFlowSpireSubPractopiaDefinition ToDefinition()
    {
        var key = $"TOPIA.SUB.{Id}";
        return new(Id, Type, IconId, IsPositive, $"{key}.name", $"{key}.function_desc", $"{key}.desc");
    }
}
