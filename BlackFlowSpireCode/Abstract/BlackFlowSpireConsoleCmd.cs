using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;

namespace BlackFlowSpire.Commands;

public abstract class BlackFlowSpireConsoleCmd : AbstractConsoleCmd
{
    public static string CommandPrefix => Entry.ModId.ToLowerInvariant() + "_";

    protected abstract string CommandName { get; }

    public sealed override string CmdName => CommandPrefix + CommandName;
    public override bool IsNetworked => false;
    public override bool DebugOnly => false;
}
