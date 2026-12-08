namespace BlackFlowSpire.Topia.Definitions.Practopia;

internal sealed class Practopia07 : BlackFlowSpirePractopiaBehavior
{
    public override int Order => 7;
    public override string Type => "rogue_6_weather_7";

    public override int GetEnergyLossIntervalTurns(int level) => level switch { 1 => 5, 2 => 4, _ => 3 };
}
