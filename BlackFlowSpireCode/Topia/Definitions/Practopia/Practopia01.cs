namespace BlackFlowSpire.Topia.Definitions.Practopia;

internal sealed class Practopia01 : BlackFlowSpirePractopiaBehavior
{
    public override int Order => 1;
    public override string Type => "rogue_6_weather_1";

    public override decimal GetEnemyAttackMultiplier(int level) => level switch { 1 => 1.10m, 2 => 1.20m, _ => 1.30m };
    public override decimal GetEnemyLifeMultiplier(int level) => level switch { 1 => 1.10m, 2 => 1.20m, _ => 1.30m };
    // Placeholder for extra Hound Proto enemy; not spawned yet.
    public override int GetExtraHoundProtoPlaceholderCount(int level) => level switch { 1 => 1, 2 => 1, _ => 2 };
}
