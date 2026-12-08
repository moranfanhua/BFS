using BlackFlowSpire.Map.Presentation;
using Godot;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace BlackFlowSpire.Ui;

internal static class BlackFlowSpireBugPopup
{
    private static readonly object SyncRoot = new();
    private static readonly List<string> PendingDetails = [];

    public static void Report(string detail)
    {
        Entry.Logger.Error($"[BlackFlowSpire] {detail}");
        lock (SyncRoot)
        {
            if (!PendingDetails.Contains(detail))
                PendingDetails.Add(detail);
        }

        TryScheduleFlush();
    }

    public static void FlushPending()
    {
        if (NModalContainer.Instance is not { } container)
            return;

        string detail;
        lock (SyncRoot)
        {
            if (PendingDetails.Count == 0)
                return;
            detail = string.Join("\n", PendingDetails);
            PendingDetails.Clear();
        }

        var title = BlackFlowSpireText.Get("UI.BUG_POPUP.title");
        var body = BlackFlowSpireText.Get("UI.BUG_POPUP.body", ("Detail", detail));
        var popup = NErrorPopup.Create(title, body, showReportBugButton: false);
        if (popup == null)
            return;

        if (container.OpenModal != null)
            container.Clear();
        container.Add(popup);
    }

    private static void TryScheduleFlush()
    {
        if (NModalContainer.Instance == null)
            return;

        Callable.From(FlushPending).CallDeferred();
    }
}
