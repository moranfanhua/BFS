using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Weather;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;

namespace BlackFlowSpire.Commands;

public sealed class BlackFlowSpireWeatherConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => Entry.ModId.ToLowerInvariant() + "_weather";
    public override string Args => "[set <mainId> [subId] | clear | utopia <variationId|none>]";
    public override string Description => "Inspect or change Practopia and Utopia on the current forest floor.";
    public override bool IsNetworked => false;
    public override bool DebugOnly => false;

    public override CmdResult Process(Player? issuingPlayer, string[] args)
    {
        try
        {
            return args switch
            {
                [] => BlackFlowSpireExplorationConsole.Apply((map, progress) => (Describe(map, progress), false)),
                ["set", var main] => SetWeather(main, null),
                ["set", var main, var sub] => SetWeather(main, sub),
                ["clear"] => BlackFlowSpireExplorationConsole.Apply((map, progress) =>
                {
                    var changed = BlackFlowSpireWeatherRules.ClearWeather(map, progress);
                    return (Describe(map, progress), changed);
                }),
                ["utopia", var id] => BlackFlowSpireExplorationConsole.Apply((map, progress) =>
                {
                    var changed = BlackFlowSpireWeatherRules.SetVariation(map, id == "none" ? null : id);
                    return (Describe(map, progress), changed);
                }),
                _ => new(false, $"Usage: {CmdName} {Args}")
            };
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            return new(false, error.Message);
        }
    }

    private static CmdResult SetWeather(string main, string? sub) => BlackFlowSpireExplorationConsole.Apply((map, progress) =>
    {
        BlackFlowSpireWeatherRules.ApplyWeather(map, main, sub);
        return (Describe(map, progress), true);
    });

    private static string Describe(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        var practopia = map.Weather is { } weather
            ? $"{weather.MainWeatherId} / {weather.SubWeatherId ?? "none"} ({(weather.Cleared ? "cleared" : "active")}), "
                + $"eye={weather.EyeNodeId?.ToString() ?? "none"}, steps={weather.WeatherStep}, affected=[{string.Join(", ", weather.AffectedNodeIds)}]"
            : "none";
        var utopia = map.Variations.Count > 0 ? string.Join(", ", map.Variations) : "none";
        var notice = progress.PendingWeatherClear is { } pending
            ? $"{pending.MainWeatherId} / {pending.SubWeatherId ?? "none"}" : "none";
        return $"Practopia: {practopia}\nUtopia: {utopia}\nPending clear notice: {notice}";
    }
}
