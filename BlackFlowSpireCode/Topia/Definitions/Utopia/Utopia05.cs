namespace BlackFlowSpire.Topia.Definitions.Utopia;

internal sealed class Utopia05 : BlackFlowSpireUtopiaBehavior
{
    public override int Order => 5;
    public override string Id => "variation_5";
    public override BlackFlowSpireUtopiaCategory Category => BlackFlowSpireUtopiaCategory.Map;
    public override bool RefreshesUnvisitedNodesOnMove => true;
}
