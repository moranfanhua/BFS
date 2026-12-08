namespace BlackFlowSpire.Topia.Definitions.Practopia;

internal sealed class Practopia02 : BlackFlowSpirePractopiaBehavior
{
    public override int Order => 2;
    public override string Type => "rogue_6_weather_2";

    public override decimal GetSandstormAttackPenalty(int level, bool isSinglePlayer)
        {
            var penalty = level switch { 1 => 0.20m, 2 => 0.35m, _ => 0.50m };
            return isSinglePlayer ? penalty * 0.5m : penalty;
        }
}
