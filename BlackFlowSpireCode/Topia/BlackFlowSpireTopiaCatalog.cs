namespace BlackFlowSpire.Topia;

public static class BlackFlowSpireTopiaCatalog
{
    // cn_roguelike_topic_table.json, modules.rogue_6.weather and details.rogue_6.variationData.
    public static IReadOnlyList<BlackFlowSpirePractopiaDefinition> AllPractopias { get; } = Array.AsReadOnly(
        BlackFlowSpireTopiaRegistry.AllPractopiaBehaviors.SelectMany(behavior => behavior.BuildDefinitions()).ToArray());

    public static IReadOnlyList<BlackFlowSpireSubPractopiaDefinition> AllSubPractopias { get; } = Array.AsReadOnly(
        BlackFlowSpireTopiaRegistry.AllSubPractopiaBehaviors.Select(behavior => behavior.ToDefinition()).ToArray());

    public static IReadOnlyList<BlackFlowSpireUtopiaDefinition> AllUtopias { get; } = Array.AsReadOnly(
        BlackFlowSpireTopiaRegistry.AllUtopiaBehaviors.Select(behavior => behavior.ToDefinition()).ToArray());

    private static readonly Dictionary<string, BlackFlowSpirePractopiaDefinition> PractopiaById =
        AllPractopias.ToDictionary(practopia => practopia.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, BlackFlowSpireSubPractopiaDefinition> SubPractopiaById =
        AllSubPractopias.ToDictionary(subPractopia => subPractopia.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, BlackFlowSpireUtopiaDefinition> UtopiaById =
        AllUtopias.ToDictionary(utopia => utopia.Id, StringComparer.Ordinal);
    private static readonly Dictionary<int, IReadOnlyList<BlackFlowSpirePractopiaDefinition>> PractopiasByLevel =
        AllPractopias.GroupBy(practopia => practopia.Level).ToDictionary(group => group.Key,
            group => (IReadOnlyList<BlackFlowSpirePractopiaDefinition>)Array.AsReadOnly(group.ToArray()));

    public static BlackFlowSpirePractopiaDefinition? FindPractopia(string? id) =>
        id == null ? null : PractopiaById.GetValueOrDefault(id);
    public static BlackFlowSpireSubPractopiaDefinition? FindSubPractopia(string? id) =>
        id == null ? null : SubPractopiaById.GetValueOrDefault(id);
    public static BlackFlowSpireUtopiaDefinition? FindUtopia(string? id) =>
        id == null ? null : UtopiaById.GetValueOrDefault(id);

    public static IReadOnlyList<BlackFlowSpirePractopiaDefinition> PractopiasForLevel(int level) =>
        PractopiasByLevel.GetValueOrDefault(level) ?? [];
}
