namespace BlackFlowSpire.Topia.Definitions.Utopia;

internal sealed class Utopia02 : BlackFlowSpireUtopiaBehavior
{
    public override int Order => 2;
    public override string Id => "variation_2";
    public override BlackFlowSpireUtopiaCategory Category => BlackFlowSpireUtopiaCategory.Bat;
    public override int SkillCostDiscount => 1;
    public override bool CyclesHandOnSkillPlay => true;
}
