using System.Text.Json.Serialization;

namespace BlackFlowSpire.Stages;

[JsonConverter(typeof(JsonStringEnumConverter<BlackFlowSpireBattleVariant>))]
public enum BlackFlowSpireBattleVariant { Normal, Emergency, Boss }
