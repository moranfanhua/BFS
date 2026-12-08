namespace BlackFlowSpire.Topia.Definitions.Utopia;

internal sealed class Utopia03 : BlackFlowSpireUtopiaBehavior
{
    public override int Order => 3;
    public override string Id => "variation_3";
    public override BlackFlowSpireUtopiaCategory Category => BlackFlowSpireUtopiaCategory.Bat;
    public override decimal EndTurnLifeLossFraction => 0.05m;
}
