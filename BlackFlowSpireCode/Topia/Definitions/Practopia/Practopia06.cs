namespace BlackFlowSpire.Topia.Definitions.Practopia;

internal sealed class Practopia06 : BlackFlowSpirePractopiaBehavior
{
    public override int Order => 6;
    public override string Type => "rogue_6_weather_6";

    public override decimal GetCombatStartAllyLifeLossFraction(int level) => level switch { 1 => 0.30m, 2 => 0.50m, _ => 0.70m };
}
