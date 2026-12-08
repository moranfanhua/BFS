namespace BlackFlowSpire.Topia.Definitions.Practopia;

internal sealed class Practopia08 : BlackFlowSpirePractopiaBehavior
{
    public override int Order => 8;
    public override string Type => "rogue_6_weather_8";
    public override bool IsPositive => true;

    public override decimal GetAllyAttackMultiplier(int level) => level switch { 1 => 1.10m, 2 => 1.15m, _ => 1.20m };
    public override decimal GetAllyLifeMultiplier(int level) => level switch { 1 => 1.10m, 2 => 1.20m, _ => 1.30m };
    public override bool GrantsRandomPartOnVictory(int level) => true;
}
