namespace BlackFlowSpire.Topia.Definitions.Utopia;

internal sealed class Utopia06 : BlackFlowSpireUtopiaBehavior
{
    public override int Order => 6;
    public override string Id => "variation_6";
    public override BlackFlowSpireUtopiaCategory Category => BlackFlowSpireUtopiaCategory.Map;
    public override bool ForcesResidentStronghold => true;
    public override int ExtraResidentCount => 2;
}
