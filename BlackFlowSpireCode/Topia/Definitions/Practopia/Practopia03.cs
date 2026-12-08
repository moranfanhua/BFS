namespace BlackFlowSpire.Topia.Definitions.Practopia;

internal sealed class Practopia03 : BlackFlowSpirePractopiaBehavior
{
    public override int Order => 3;
    public override string Type => "rogue_6_weather_3";

    public override int GetDrawPenaltyIntervalTurns(int level) => level switch { 1 => 4, 2 => 3, _ => 2 };
}
