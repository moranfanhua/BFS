using BlackFlowSpire.Combat;
using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Shop;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using static BlackFlowSpire.Ui.BlackFlowSpireBattleSettlementArt;

namespace BlackFlowSpire.Ui;

internal static class BlackFlowSpireStashedTicketUi
{
    internal static readonly Vector2 CanvasSize = new(1280, 720);

    internal static T Scene<T>(string name) where T : Control =>
        ResourceLoader.Load<PackedScene>($"res://BlackFlowSpire/Scenes/Ui/StashedTickets/BlackFlowSpire{name}.tscn").Instantiate<T>();

    internal static string Text(string key, params (string Name, object Value)[] values) =>
        BlackFlowSpireText.Get("UI.STASHED_TICKET." + key, values);

    internal static string Count(int count) => $"{count}/{BlackFlowSpireStashedTickets.Capacity}";

    internal static void Fit(Control canvas, Vector2 size)
    {
        var scale = Math.Min(size.X / CanvasSize.X, size.Y / CanvasSize.Y);
        canvas.Scale = Vector2.One * scale;
        canvas.Position = (size - CanvasSize * scale) / 2;
    }

    internal static BlackFlowSpireStashedTicketUseView? TryShow(Control owner, RunState state, Action close)
    {
        if (!BlackFlowSpireTeam.CanTravel(state) || LocalContext.GetMe(state) is not { } player
            || BlackFlowSpireStashedTicketService.For(state, player.NetId).Count == 0) return null;
        var view = new BlackFlowSpireStashedTicketUseView(state, player, close);
        owner.AddChild(view);
        view.DefaultFocus?.GrabFocus();
        return view;
    }

    internal static void BindTicket(Control item, BlackFlowSpireStashedTicket ticket)
    {
        var key = BlackFlowSpireCardPack.TextKey(ticket.Kind);
        item.GetNode<Label>("Title").Text = BlackFlowSpireText.Get(key + ".title");
        var description = ticket.OpenedOption is { } option
            ? Text("opened", ("Rarity", BlackFlowSpireBattleCardPackReward.Choices[option].Rarity?.ToLocString().GetFormattedText()
                ?? BlackFlowSpireText.Get("UI.CARD_PACK_RARITY.random")))
            : BlackFlowSpireText.Get(key + ".description");
        item.GetNode<Label>("Description").Text = description;
    }

    internal static void Configure(Button button, string title)
    {
        BlackFlowSpireMapAssets.ClearButtonStyle(button);
        button.AddThemeStyleboxOverride("focus", BlackFlowSpireTheme.Box(Colors.Transparent, new Color("bdb491"), 2));
        button.AccessibilityName = title;
    }
}

internal sealed partial class BlackFlowSpireStashedTicketUseView(RunState state, Player player, Action close) : Control
{
    private Control _canvas = null!;
    private Control _tickets = null!;
    private Button _confirm = null!;
    private Button _leave = null!;
    private readonly List<(BlackFlowSpireStashedTicket Ticket, Button Item)> _items = [];
    private BlackFlowSpireStashedTicket? _selected;
    private Control? _cardPicker;
    private Control? _cardFocus;
    private bool _confirmLeave;
    private bool _shownLeaveCheck;
    private Tween? _leavePlayback;
    private Label _leaveCheckText = null!;
    private float _leaveWidth;
    private bool _busy;

    internal Control? DefaultFocus => GetNodeOrNull<BlackFlowSpireCardPackRarityScreen>("BlackFlowSpireCardPackRarity")
        is { Visible: true } rarity ? rarity.DefaultFocusedControl : _cardFocus ?? (Control?)_items.FirstOrDefault().Item ?? _leave;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        _canvas = BlackFlowSpireStashedTicketUi.Scene<Control>("StashedTicketUse");
        AddChild(_canvas);
        _tickets = _canvas.GetNode<Control>("Tickets");
        _confirm = _canvas.GetNode<Button>("Confirm");
        _leave = _canvas.GetNode<Button>("Leave");
        _leaveWidth = _leave.Size.X;
        _leaveCheckText = (Label)_leave.GetNode<Label>("Text").Duplicate(0);
        _leaveCheckText.AddThemeFontSizeOverride("font_size", 18);
        _leaveCheckText.Modulate = new(1, 1, 1, 0);
        _leave.AddChild(_leaveCheckText);
        _confirm.Pressed += () => TaskHelper.RunSafely(Confirm());
        _leave.Pressed += Leave;
        Resized += Layout;
        Layout();
        RefreshItems();
        BlackFlowSpireLocalization.RefreshWithLocale(this, RefreshText);
        PlayEntry();
    }

    private void Layout() => BlackFlowSpireStashedTicketUi.Fit(_canvas, Size);

    private void PlayEntry()
    {
        // rl6_stashed_ticket_use_view_entry_anim animates the right content independently.
        _canvas.Modulate = new Color(1, 1, 1, 0);
        var slide = CreateTween().SetParallel();
        slide.TweenProperty(_canvas, "modulate:a", 1f, 0.5833);
        foreach (var node in new[] { _tickets, _confirm, _leave, _canvas.GetNode<Control>("EmptyIcon"),
                     _canvas.GetNode<Control>("EmptyBackground"), _canvas.GetNode<Control>("EmptyText") })
        {
            var x = node.Position.X;
            node.Position = new(x - 235.1935f, node.Position.Y);
            node.Modulate = new Color(1, 1, 1, 0);
            slide.TweenProperty(node, "modulate:a", 1f, 0.6667);
            var move = CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            move.TweenProperty(node, "position:x", x - 81.065f, 0.1);
            move.TweenProperty(node, "position:x", x - 14.0352f, 0.25);
            move.TweenProperty(node, "position:x", x, 0.65);
        }
    }

    private void RefreshItems()
    {
        foreach (var (_, item) in _items)
        {
            _tickets.RemoveChild(item);
            item.QueueFree();
        }
        _items.Clear();
        foreach (var ticket in BlackFlowSpireStashedTicketService.For(state, player.NetId))
        {
            var item = BlackFlowSpireStashedTicketUi.Scene<Button>("StashedTicketUseItem");
            var index = _items.Count;
            item.Position = new(index % 2 * 455, index / 2 * 180);
            _tickets.AddChild(item);
            item.Pressed += () =>
            {
                if (_busy) return;
                _selected = _selected?.Id == ticket.Id ? null : ticket;
                _confirmLeave = false;
                RefreshState();
            };
            _items.Add((ticket, item));
        }
        RefreshText();
    }

    private void RefreshText()
    {
        _canvas.GetNode<Label>("Title").Text = BlackFlowSpireStashedTicketUi.Text("use_title");
        _canvas.GetNode<Label>("Description").Text = BlackFlowSpireStashedTicketUi.Text("use_description");
        _canvas.GetNode<Label>("EmptyText").Text = BlackFlowSpireStashedTicketUi.Text("empty");
        var confirm = BlackFlowSpireStashedTicketUi.Text("use");
        _confirm.GetNode<Label>("Text").Text = confirm;
        BlackFlowSpireStashedTicketUi.Configure(_confirm, confirm);
        foreach (var (ticket, item) in _items)
        {
            BlackFlowSpireStashedTicketUi.BindTicket(item, ticket);
            BlackFlowSpireStashedTicketUi.Configure(item, item.GetNode<Label>("Title").Text);
        }
        RefreshState();
    }

    private void RefreshState()
    {
        var empty = _items.Count == 0;
        foreach (var path in new[] { "EmptyIcon", "EmptyBackground", "EmptyText" })
            _canvas.GetNode<Control>(path).Visible = empty;
        _confirm.Disabled = _busy || _selected == null || _confirmLeave;
        _confirm.GetNode<TextureRect>("Available").Visible = !_confirm.Disabled;
        _confirm.GetNode<TextureRect>("Unavailable").Visible = _confirm.Disabled;
        _leave.Disabled = _busy;
        var leave = BlackFlowSpireStashedTicketUi.Text(_confirmLeave ? "leave_confirm" : "leave");
        _leave.GetNode<Label>("Text").Text = BlackFlowSpireStashedTicketUi.Text("leave");
        _leaveCheckText.Text = BlackFlowSpireStashedTicketUi.Text("leave_confirm");
        if (_shownLeaveCheck != _confirmLeave) PlayLeaveCheck();
        BlackFlowSpireStashedTicketUi.Configure(_leave, leave);
        foreach (var (ticket, item) in _items)
        {
            item.Disabled = _busy || _confirmLeave;
            item.GetNode<Control>("Outline").Visible = ticket.Id == _selected?.Id;
        }
    }

    private void PlayLeaveCheck()
    {
        _shownLeaveCheck = _confirmLeave;
        _leavePlayback?.Kill();
        var clip = BlackFlowSpirePresentationClip.Load("stashed-ticket", "rl6_stashed_ticket_use_exit_check");
        var normal = _leave.GetNode<Control>("Normal");
        var confirmation = _leave.GetNode<Control>("Confirmation");
        var text = _leave.GetNode<Control>("Text");
        confirmation.Show();
        var firstWidth = clip.Sample("", "m_SizeDelta.x", 0);
        _leavePlayback = clip.Play(_leave, time =>
        {
            _leave.Size = new(_leaveWidth + clip.Sample("", "m_SizeDelta.x", time) - firstWidth, _leave.Size.Y);
            text.Modulate = new(1, 1, 1, clip.Sample("text_exit", "m_Color.a", time));
            _leaveCheckText.Modulate = new(1, 1, 1, clip.Sample("text_exit_check", "m_Color.a", time));
            var alpha = clip.Sample("exit_check", "m_Color.a", time);
            confirmation.Modulate = new(1, 1, 1, alpha);
            normal.Modulate = new(1, 1, 1, 1 - alpha);
        }, reverse: !_confirmLeave);
        _leavePlayback.Finished += () => _leavePlayback = null;
    }

    private void Leave()
    {
        if (_busy || _leavePlayback != null) return;
        if (_confirmLeave)
        {
            close();
            return;
        }
        _confirmLeave = true;
        RefreshState();
    }

    private async Task Confirm()
    {
        if (_busy || _selected is not { } selection || !BlackFlowSpireTeam.CanTravel(state)) return;
        var ticket = BlackFlowSpireStashedTicketService.For(state, player.NetId).FirstOrDefault(item => item.Id == selection.Id);
        if (ticket == null)
        {
            _selected = null;
            RefreshItems();
            return;
        }
        _selected = ticket;
        _busy = true;
        RefreshState();
        try
        {
            if (ticket.OpenedOption == null)
            {
                var options = BlackFlowSpireCardPack.CreateBattleOptions(player, ticket.Kind, ticket.RoomType);
                var pool = BlackFlowSpireCardPack.GetPossibleCards(player, options).ToArray();
                if (pool.Length == 0) return;
                var option = await BlackFlowSpireCardPackRarityScreen.Choose(player, BlackFlowSpireCardPack.TextKey(ticket.Kind),
                    BlackFlowSpireBattleCardPackReward.Choices, pool.Select(card => card.Rarity).ToHashSet(), null, pool[0], embeddedIn: this);
                if (!IsInsideTree() || option == null
                    || !await BlackFlowSpireStashedTicketService.OpenForPlayer(state, player, ticket.Id, option.Value)) return;
                if (await WaitForOpenedTicket(ticket.Id) is not { } opened) return;
                ticket = _selected = opened;
            }
            if (!IsInsideTree()) return;
            BuildCardPicker(ticket);
        }
        finally
        {
            _busy = false;
            if (IsInsideTree() && _cardPicker == null)
            {
                RefreshState();
                (_selected != null && !_confirm.Disabled ? _confirm : DefaultFocus)?.GrabFocus();
            }
        }
    }

    private async Task<BlackFlowSpireStashedTicket?> WaitForOpenedTicket(long id)
    {
        // The operator reply can arrive before the guest processes the command's final snapshot.
        var until = Time.GetTicksMsec() + 5000;
        while (IsInsideTree() && BlackFlowSpireRuntime.CanContinueRun && Time.GetTicksMsec() < until)
        {
            var ticket = BlackFlowSpireStashedTicketService.For(state, player.NetId).FirstOrDefault(item => item.Id == id);
            if (ticket is { OpenedOption: not null, Cards.Length: > 0 }) return ticket;
            if (!BlackFlowSpireTeam.IsGuest || !RunManager.Instance.NetService.IsConnected) break;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        return null;
    }

    private void BuildCardPicker(BlackFlowSpireStashedTicket ticket)
    {
        var layer = new Control { Size = BlackFlowSpireStashedTicketUi.CanvasSize, MouseFilter = MouseFilterEnum.Stop };
        _canvas.AddChild(layer);
        _cardPicker = layer;
        Rect(layer, new Color("141b1cee"), 0, 0, 1280, 720);
        Label(layer, new LocString("gameplay_ui", "CHOOSE_CARD_HEADER").GetFormattedText(), 0, 80, 1280, 60, 28,
            alignment: HorizontalAlignment.Center);
        var holders = new List<NGridCardHolder>();
        for (var index = 0; index < ticket.Cards.Length; index++)
        {
            var cardIndex = index;
            var card = CardModel.FromSerializable(BlackFlowSpireStashedTicketService.ReadCard(ticket.Cards[index]));
            card.Owner = player;
            SaveManager.Instance.MarkCardAsSeen(card);
            var cardNode = NCard.Create(card)!;
            var holder = NGridCardHolder.Create(cardNode)!;
            layer.AddChild(holder);
            holder.Position = new(640 + (index - (ticket.Cards.Length - 1) / 2f) * 287, 343);
            holder.Scale = Vector2.One * 0.82f;
            holder.Connect(NCardHolder.SignalName.Pressed, Callable.From<NCardHolder>(_ =>
                TaskHelper.RunSafely(Redeem(ticket.Id, cardIndex))));
            cardNode.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            holders.Add(holder);
        }
        var back = new Button { Text = BlackFlowSpireStashedTicketUi.Text("back"), Position = new(525, 601), Size = new(230, 52) };
        layer.AddChild(back);
        back.Pressed += CloseCardPicker;
        _tickets.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        _confirm.FocusMode = _leave.FocusMode = FocusModeEnum.None;
        for (var index = 0; index < holders.Count; index++)
        {
            var holder = holders[index];
            holder.FocusNeighborLeft = holders[(index + holders.Count - 1) % holders.Count].GetPath();
            holder.FocusNeighborRight = holders[(index + 1) % holders.Count].GetPath();
            holder.FocusNeighborBottom = back.GetPath();
        }
        var initial = holders[holders.Count / 2];
        back.FocusNeighborTop = initial.GetPath();
        _cardFocus = initial;
        initial.GrabFocus();
    }

    private async Task Redeem(long id, int index)
    {
        if (_busy || _cardPicker == null) return;
        _busy = true;
        try
        {
            if (await BlackFlowSpireStashedTicketService.RedeemForPlayer(state, player, id, index) && IsInsideTree())
            {
                var until = Time.GetTicksMsec() + 5000;
                while (BlackFlowSpireTeam.IsGuest && RunManager.Instance.NetService.IsConnected && IsInsideTree()
                    && BlackFlowSpireStashedTicketService.For(state, player.NetId).Any(ticket => ticket.Id == id)
                    && Time.GetTicksMsec() < until)
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (IsInsideTree()) close();
            }
        }
        finally { _busy = false; }
    }

    private void CloseCardPicker()
    {
        if (_busy || _cardPicker == null) return;
        _cardPicker.Hide();
        _cardPicker.QueueFree();
        _cardPicker = null;
        _cardFocus = null;
        _tickets.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        _confirm.FocusMode = _leave.FocusMode = FocusModeEnum.All;
        RefreshItems();
        (_confirm.Disabled ? DefaultFocus : _confirm)?.GrabFocus();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_busy || !IsVisibleInTree()) return;
        if (input.IsActionPressed(MegaInput.cancel) || input.IsActionPressed(MegaInput.back))
        {
            if (_cardPicker != null) CloseCardPicker();
            else if (_confirmLeave)
            {
                _confirmLeave = false;
                RefreshState();
            }
            else Leave();
        }
        else if (input.IsActionPressed(MegaInput.select) && GetViewport().GuiGetFocusOwner() is Button button
            && !button.Disabled && IsAncestorOf(button))
            button.EmitSignal(BaseButton.SignalName.Pressed);
        else return;
        GetViewport().SetInputAsHandled();
    }
}
