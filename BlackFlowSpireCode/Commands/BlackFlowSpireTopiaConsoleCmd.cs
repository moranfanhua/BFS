using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Topia;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Players;

namespace BlackFlowSpire.Commands;

public sealed class BlackFlowSpireTopiaConsoleCmd : AbstractConsoleCmd
{
    public override string CmdName => "bfs_topia";
    public override string Args => "[set <practopiaId> [subPractopiaId] | clear | utopia <utopiaId|none>]";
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
                ["set", var main] => SetTopia(main, null),
                ["set", var main, var sub] => SetTopia(main, sub),
                ["clear"] => BlackFlowSpireExplorationConsole.Apply((map, progress) =>
                {
                    var changed = BlackFlowSpireTopiaRules.ClearTopia(map, progress);
                    return (Describe(map, progress), changed);
                }),
                ["utopia", var id] => BlackFlowSpireExplorationConsole.Apply((map, progress) =>
                {
                    var changed = BlackFlowSpireTopiaRules.SetUtopia(map, id == "none" ? null : id);
                    if (changed && BlackFlowSpireTopiaRules.ForcesResidentStronghold(map))
                    {
                        BlackFlowSpireResidentAssignments.Populate(map);
                        BlackFlowSpireResidentEncounterService.Populate(map);
                        if (BlackFlowSpireRuntime.State?.Map is BlackFlowSpireActMap adapter) adapter.RefreshPointTypes();
                    }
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

    private static CmdResult SetTopia(string main, string? sub) => BlackFlowSpireExplorationConsole.Apply((map, progress) =>
    {
        BlackFlowSpireTopiaRules.ApplyTopia(map, main, sub);
        return (Describe(map, progress), true);
    });

    private static string Describe(BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        var practopia = map.Topia is { } topia
            ? $"{topia.PractopiaId} / {topia.SubPractopiaId ?? "none"} ({(topia.Cleared ? "cleared" : "active")}), "
                + $"eye={topia.EyeNodeId?.ToString() ?? "none"}, steps={topia.TopiaStep}, affected=[{string.Join(", ", topia.AffectedNodeIds)}]"
            : "none";
        var utopia = map.Utopias.Count > 0 ? string.Join(", ", map.Utopias) : "none";
        var notice = progress.PendingTopiaClear is { } pending
            ? $"{pending.PractopiaId} / {pending.SubPractopiaId ?? "none"}" : "none";
        return $"Practopia: {practopia}\nUtopia: {utopia}\nPending clear notice: {notice}";
    }
}
