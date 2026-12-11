namespace BlackFlowSpire.Stages;

public static class BlackFlowSpireStageRegistry
{
    public static IReadOnlyList<BlackFlowSpireStageDefinition> All { get; } =
        Array.AsReadOnly(Discover().OrderBy(stage => stage.Id, StringComparer.Ordinal).ToArray());

    private static IEnumerable<BlackFlowSpireStageDefinition> Discover()
    {
        var baseType = typeof(BlackFlowSpireStageDefinition);
        foreach (var type in baseType.Assembly.GetTypes())
        {
            if (type.IsAbstract || !type.IsSubclassOf(baseType)) continue;
            yield return (BlackFlowSpireStageDefinition)Activator.CreateInstance(type, nonPublic: true)!;
        }
    }
}
