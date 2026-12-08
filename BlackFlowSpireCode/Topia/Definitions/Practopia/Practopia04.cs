namespace BlackFlowSpire.Topia.Definitions.Practopia;

internal sealed class Practopia04 : BlackFlowSpirePractopiaBehavior
{
    public override int Order => 4;
    public override string Type => "rogue_6_weather_4";

    public override decimal GetAllyDamageTakenMultiplier(int level) => level switch { 1 => 1.25m, 2 => 1.40m, _ => 1.70m };
}
