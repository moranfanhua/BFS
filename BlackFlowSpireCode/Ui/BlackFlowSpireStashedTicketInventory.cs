using BlackFlowSpire.Integration;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui;

internal sealed class BlackFlowSpireStashedTicketInventory
{
    private readonly RunState _state;
    private readonly Button _button;
    private readonly Control _panel;
    private readonly Control _tickets;
    private BlackFlowSpireStashedTicket[] _shown = [];

    internal bool IsOpen => _panel.Visible;

    internal BlackFlowSpireStashedTicketInventory(Control canvas, RunState state, Action onOpen)
    {
        _state = state;
        _panel = BlackFlowSpireStashedTicketUi.Scene<Control>("StashedTicketInventory");
        _panel.Position = new(473, -382);
        _panel.Hide();
        canvas.AddChild(_panel);
        _tickets = _panel.GetNode<Control>("Tickets");
        _button = BlackFlowSpireStashedTicketUi.Scene<Button>("StashedTicketInventoryButton");
        _button.Position = new(969, 9);
        canvas.AddChild(_button);
        _button.Pressed += () =>
        {
            if (IsOpen) Close();
            else
            {
                onOpen();
                RefreshText();
                _panel.Show();
                _panel.Modulate = new Color(1, 1, 1, 0);
                _panel.CreateTween().TweenProperty(_panel, "modulate:a", 1f, 0.18);
            }
        };
        RefreshText();
    }

    internal void Refresh()
    {
        if (LocalContext.GetMe(_state) is not { } player) return;
        var tickets = BlackFlowSpireStashedTicketService.For(_state, player.NetId);
        if (_shown.SequenceEqual(tickets)) return;
        var reveal = _shown.Length == 0 && tickets.Count > 0;
        _shown = tickets.ToArray();
        RefreshText();
        if (reveal)
        {
            var clip = BlackFlowSpirePresentationClip.Load("stashed-ticket", "stashed_ticket_object_show");
            var origin = _button.Position;
            var finalY = clip.Sample("panel_content", "m_AnchoredPosition.y", clip.Length);
            clip.Play(_button, time =>
            {
                _button.Position = origin + new Vector2(0, finalY - clip.Sample("panel_content", "m_AnchoredPosition.y", time));
                _button.Modulate = new(1, 1, 1, clip.Sample("panel_content", "m_Alpha", time));
            });
        }
    }

    internal void RefreshText()
    {
        var title = BlackFlowSpireStashedTicketUi.Text("inventory");
        BlackFlowSpireStashedTicketUi.Configure(_button, title);
        _button.TooltipText = title;
        _button.GetNode<Label>("Count").Text = _shown.Length.ToString();
        _panel.GetNode<Label>("Title").Text = title;
        _panel.GetNode<Label>("Count").Text = BlackFlowSpireStashedTicketUi.Count(_shown.Length);
        _panel.GetNode<Label>("Description").Text = BlackFlowSpireStashedTicketUi.Text("inventory_hint");
        var height = 100 + _shown.Length * 94;
        _panel.Position = new(_panel.Position.X, -height);
        _panel.Size = new(_panel.Size.X, height);
        _panel.GetNode<Control>("Background").Size = _panel.Size;
        foreach (var child in _tickets.GetChildren())
        {
            _tickets.RemoveChild(child);
            child.QueueFree();
        }
        for (var index = 0; index < _shown.Length; index++)
        {
            var item = BlackFlowSpireStashedTicketUi.Scene<Control>("StashedTicketInventoryItem");
            item.Position = new(0, index * 94);
            _tickets.AddChild(item);
            BlackFlowSpireStashedTicketUi.BindTicket(item, _shown[index]);
        }
    }

    internal void Close() => _panel.Hide();
}
