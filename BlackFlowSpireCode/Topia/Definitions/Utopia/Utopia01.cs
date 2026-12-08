namespace BlackFlowSpire.Topia.Definitions.Utopia;

internal sealed class Utopia01 : BlackFlowSpireUtopiaBehavior
{
    public override int Order => 1;
    public override string Id => "variation_1";
    public override BlackFlowSpireUtopiaCategory Category => BlackFlowSpireUtopiaCategory.Bat;
    public override decimal GetAllyDamageMultiplier(bool isFrontlineEnemy) => isFrontlineEnemy ? 1.3m : 0.7m;
}
