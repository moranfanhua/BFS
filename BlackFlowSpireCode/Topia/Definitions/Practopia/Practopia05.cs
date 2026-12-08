namespace BlackFlowSpire.Topia.Definitions.Practopia;

internal sealed class Practopia05 : BlackFlowSpirePractopiaBehavior
{
    public override int Order => 5;
    public override string Type => "rogue_6_weather_5";

    public override decimal GetPartSaleMultiplier(int level) => level switch { 1 => 0.90m, 2 => 0.70m, _ => 0.50m };
    public override int GetShopSlotReduction(int level) => level switch { 1 => 1, 2 => 2, _ => 3 };
}
