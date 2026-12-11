namespace BlackFlowSpire.Topia.Definitions.Utopia;

internal sealed class Utopia04 : BlackFlowSpireUtopiaBehavior
{
    public override int Order => 4;
    public override string Id => "variation_4";
    public override BlackFlowSpireUtopiaCategory Category => BlackFlowSpireUtopiaCategory.Bat;
    public override bool IsEligibleForRandomPool(bool isMultiplayer) => isMultiplayer;
    public override int GetAllySpeedBonus(bool hasOtherAliveAlly) => hasOtherAliveAlly ? 30 : -50;
}
