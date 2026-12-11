using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui;

internal sealed partial class BlackFlowSpireEmployUi(RunState state, Player player, int nodeId) : Control
{
    private const string NodeName = "BlackFlowSpireEmploy";
    private const string ShopScenes = "res://BlackFlowSpire/Scenes/Shop/";
    private const string CardScene = "res://scenes/cards/card.tscn";
    private static readonly Color RefreshActive = new("23d0b3");
    private static readonly Color RefreshInactive = new("bcbcbc");
    private static readonly Color HireActive = new("3d3d3d");
    private static readonly Color HireInactive = new("ededed");
    private static readonly Color RemainActive = new("181818");
    private static readonly Color RemainInactive = Colors.White;
    private static readonly Color BlockedStatus = new("ffd3bd");
    private static readonly Color HiredStatus = new("c4e1d0");

    private sealed record Tile(Button Button, CardModel Card, Label Title, Label Price, Label Status,
        Control Gold, Control Preview, Control Selection, Control CantAfford, Button Detail);

    private readonly List<Tile> _tiles = [];
    private Control _scene = null!;
    private Control _content = null!;
    private ScrollContainer _scroll = null!;
    private GridContainer _grid = null!;
    private Button _hire = null!;
    private Button _leave = null!;
    private Button _refresh = null!;
    private Control _refreshCost = null!;
    private Control _refreshLayer = null!;
    private Control _leaveLayer = null!;
    private Button _refreshConfirm = null!;
    private Button _refreshCancel = null!;
    private Button _leaveConfirm = null!;
    private BlackFlowSpireEmployStock? _stock;
    private int _displayedRefreshes = -1;
    private readonly Dictionary<string, int> _lastDialogue = [];
    private int? _selected;
    private int? _refreshQuote;
    private string _message = "dialogue.enter.1";
    private CardModel? _hiredCard;
    private bool _busy;
    private bool _leaveRequested;
    private bool _leaveMenuSettled;
    private bool _interactive;
    private bool _canLeave;
    private int _displayedGold;
    private int _displayedHires;

    private Control? DefaultFocus
    {
        get
        {
            if (_refreshLayer.Visible) return _refreshCancel;
            if (_leaveLayer.Visible) return _leaveConfirm.Disabled ? null : _leaveConfirm;
            return (Control?)_tiles.FirstOrDefault()?.Button ?? (!_refresh.Disabled ? _refresh : !_leave.Disabled ? _leave : null);
        }
    }

    internal static void Show(NMapScreen screen, RunState state, int nodeId)
    {
        if (LocalContext.GetMe(state) is not { } player) return;
        var ui = screen.GetNodeOrNull<BlackFlowSpireEmployUi>(NodeName);
        if (ui == null)
        {
            ui = new(state, player, nodeId) { Name = NodeName };
            screen.AddChild(ui);
        }
        screen.MoveChild(ui, -1);
        ui.Show();
        ui.UpdateView();
    }

    internal static Control? FocusFor(NMapScreen screen) =>
        screen.GetNodeOrNull<BlackFlowSpireEmployUi>(NodeName)?.DefaultFocus;

    internal static bool IsShowing(NMapScreen screen) =>
        screen.GetNodeOrNull<BlackFlowSpireEmployUi>(NodeName)?.IsVisibleInTree() == true;

    internal static void Dismiss(NMapScreen screen)
    {
        if (screen.GetNodeOrNull<BlackFlowSpireEmployUi>(NodeName) is not { } ui) return;
        screen.RemoveChild(ui);
        ui.QueueFree();
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _scene = ResourceLoader.Load<PackedScene>(ShopScenes + "BlackFlowSpireEmployScreen.tscn").Instantiate<Control>();
        AddChild(_scene);
        _content = _scene.GetNode<Control>("Canvas/Content");
        _scroll = _content.GetNode<ScrollContainer>("Offers");
        _grid = _scroll.GetNode<GridContainer>("Padding/Grid");
        _hire = _content.GetNode<Button>("Hire");
        _leave = _content.GetNode<Button>("Leave");
        _refresh = _content.GetNode<Button>("Refresh");
        _refreshCost = _content.GetNode<Control>("RefreshCost");
        _refreshLayer = _scene.GetNode<Control>("Canvas/RefreshLayer");
        _leaveLayer = _scene.GetNode<Control>("Canvas/LeaveLayer");
        _refreshConfirm = _refreshLayer.GetNode<Button>("Confirm");
        _refreshCancel = _refreshLayer.GetNode<Button>("Cancel");
        _leaveConfirm = _leaveLayer.GetNode<Button>("Confirm");
        _refresh.Pressed += OpenRefresh;
        _refreshCancel.Pressed += CloseRefresh;
        _refreshConfirm.Pressed += () => TaskHelper.RunSafely(Submit(BlackFlowSpireTeamAction.EmployRefresh));
        _hire.Pressed += () => TaskHelper.RunSafely(Submit(BlackFlowSpireTeamAction.EmployHire));
        _leave.Pressed += () => SetLeaveConfirmation(true);
        _leaveLayer.GetNode<Button>("Backdrop").Pressed += () => SetLeaveConfirmation(false);
        _leaveConfirm.Pressed += () => TaskHelper.RunSafely(Submit(BlackFlowSpireTeamAction.EmployLeave));
        _scene.Connect("leave_transition_finished", Callable.From<bool>(OnLeaveTransitionFinished));
        _message = PickDialogue("enter", 8);
        BindLocale();
        BlackFlowSpireLocalization.RefreshWithLocale(this, BindLocale);
    }

    public override void _Process(double delta)
    {
        var stock = BlackFlowSpireGenerationService.TeamData(state).Progress.GetValueOrDefault(state.CurrentActIndex)?
            .EmployStock.GetValueOrDefault(nodeId);
        var interactive = !_busy && !BlackFlowSpireRuntime.IsTraveling && BlackFlowSpireTeam.Idle(state);
        var canLeave = interactive && BlackFlowSpireTeam.IsOperator(state);
        if (!ReferenceEquals(stock, _stock) || (stock?.Refreshes ?? -1) != _displayedRefreshes
            || (stock?.RemainingHires ?? 0) != _displayedHires
            || interactive != _interactive || canLeave != _canLeave || player.Gold != _displayedGold)
            UpdateView();
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (_busy || !input.IsActionPressed(MegaInput.cancel) && !input.IsActionPressed(MegaInput.back)) return;
        if (_refreshLayer.Visible) CloseRefresh();
        else if (_leaveRequested) SetLeaveConfirmation(false);
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void BindLocale()
    {
        _content.GetNode<Label>("Portrait/Dialogue/NpcName").Text = Text("recruiter");
        _content.GetNode<Label>("TipRow/Text").Text = Text("tip");
        _refresh.GetNode<Label>("Caption").Text = Text("refresh");
        _hire.GetNode<Label>("Caption").Text = Text("hire");
        _leave.GetNode<Label>("Caption").Text = Text("leave");
        _leaveConfirm.GetNode<Label>("Caption").Text = Text("confirm_leave");
        _refreshLayer.GetNode<Label>("Title").Text = Text("confirm_refresh");
        _refreshConfirm.GetNode<Label>("Caption").Text = Text("refresh");
        _refreshCancel.Text = Text("cancel");
        UpdateView();
    }

    private void UpdateView()
    {
        var previousStock = _stock;
        _stock = BlackFlowSpireGenerationService.TeamData(state).Progress.GetValueOrDefault(state.CurrentActIndex)?
            .EmployStock.GetValueOrDefault(nodeId);
        _displayedGold = player.Gold;
        _interactive = !_busy && !BlackFlowSpireRuntime.IsTraveling && BlackFlowSpireTeam.Idle(state);
        _canLeave = _interactive && BlackFlowSpireTeam.IsOperator(state);
        var refreshes = _stock?.Refreshes ?? -1;
        var slots = _stock?.Candidates.GetValueOrDefault(player.NetId) ?? [];
        if (!ReferenceEquals(previousStock, _stock) || refreshes != _displayedRefreshes || _tiles.Count != slots.Length)
        {
            var focusWasInGrid = GetViewport().GuiGetFocusOwner() is { } focus && _grid.IsAncestorOf(focus);
            _displayedRefreshes = refreshes;
            _selected = null;
            BuildTiles(slots);
            if (focusWasInGrid) DefaultFocus?.GrabFocus();
        }

        var hires = _stock?.RemainingHires ?? 0;
        _displayedHires = hires;
        var nextPrice = _stock == null ? null : BlackFlowSpireEmployRules.RefreshGold(_stock);
        if (_refreshQuote.HasValue && (_refreshQuote != nextPrice || player.Gold < _refreshQuote)) CloseRefresh();
        if (_leaveRequested && !_busy && !BlackFlowSpireTeam.IsOperator(state)) SetLeaveConfirmation(false);
        var refreshEnabled = _interactive && nextPrice is int price && price <= player.Gold && slots.Length > 0;
        var collectibles = BlackFlowSpireCollectibleService.GetInventory(state);
        var hireEnabled = _interactive && _stock != null && _selected is int selected
            && BlackFlowSpireEmployRules.CanHire(_stock, slots[selected], player.Gold, collectibles);
        _refresh.Disabled = !refreshEnabled;
        _refresh.TooltipText = nextPrice == null ? Text("refresh_limit")
            : player.Gold < nextPrice ? Text("unaffordable") : Text("refresh");
        _hire.Disabled = !hireEnabled;
        _leave.Disabled = !_canLeave;
        _leave.TooltipText = BlackFlowSpireTeam.IsOperator(state) ? Text("leave") : Text("leader_leaves");
        _leaveConfirm.Disabled = !_canLeave || !_leaveRequested || !_leaveMenuSettled;
        SetArt(_hire, hireEnabled);
        SetArt(_refresh, refreshEnabled);
        SetArt(_refreshCost, refreshEnabled);
        _refreshCost.Visible = nextPrice.HasValue;
        _refreshCost.GetNode<Label>("Amount").Text = nextPrice?.ToString() ?? "";
        _refresh.GetNode<Label>("Caption").AddThemeColorOverride("font_color", refreshEnabled ? RefreshActive : RefreshInactive);
        _hire.GetNode<Label>("Caption").AddThemeColorOverride("font_color", hireEnabled ? HireActive : HireInactive);
        _hire.GetNode<Control>("RemainAvailable").Visible = hireEnabled;
        _hire.GetNode<Control>("RemainUnavailable").Visible = !hireEnabled;
        var remain = _hire.GetNode<Label>("Remain");
        remain.Text = Text("hire_remaining", ("remaining", hires), ("limit", BlackFlowSpireEmployRules.HireLimit));
        _hire.TooltipText = hires == 0 ? Text("hire_limit")
            : Text("hire_remaining_explained", ("remaining", hires), ("limit", BlackFlowSpireEmployRules.HireLimit));
        remain.AddThemeColorOverride("font_color", hireEnabled ? RemainActive : RemainInactive);
        var dialogue = _stock == null ? "loading" : slots.Length == 0 ? "no_candidates"
            : hires == 0 && _message.StartsWith("dialogue.enter.", StringComparison.Ordinal) ? "hire_limit" : _message;
        _content.GetNode<Label>("Portrait/Dialogue/Message").Text = _hiredCard is { } card && dialogue == "hired_message"
            ? Text(dialogue, ("card", card.Title)) : Text(dialogue);
        _refreshLayer.GetNode<Label>("Price").Text = _refreshQuote?.ToString() ?? "";
        _refreshLayer.GetNode<Label>("Remaining").Text = Text("refresh_remaining",
            ("remaining", BlackFlowSpireEmployRules.RefreshLimit - Math.Max(0, refreshes)));
        _refreshConfirm.Disabled = !refreshEnabled;
        for (var i = 0; i < slots.Length; i++)
        {
            var tile = _tiles[i];
            var slot = slots[i];
            var hirePrice = BlackFlowSpireEmployRules.HirePrice(slot, collectibles);
            var affordable = player.Gold >= hirePrice;
            tile.Title.Text = tile.Card.Title;
            tile.Button.TooltipText = tile.Card.Title;
            tile.Price.Text = hirePrice == 0 ? Text("free") : hirePrice.ToString();
            tile.Gold.Visible = hirePrice > 0;
            tile.Status.Text = slot.Hired ? Text("hired") : affordable ? "" : Text("unaffordable");
            tile.Status.AddThemeColorOverride("font_color", slot.Hired ? HiredStatus : BlockedStatus);
            tile.Preview.Modulate = new Color(1, 1, 1, slot.Hired ? 0.56f : affordable ? 1f : 0.74f);
            tile.CantAfford.Visible = !slot.Hired && !affordable;
            tile.Selection.Visible = _selected == i && !slot.Hired && affordable && hires > 0;
            tile.Detail.TooltipText = Text("inspect");
        }
    }

    private void BuildTiles(BlackFlowSpireEmploySlot[] slots)
    {
        foreach (var tile in _tiles)
        {
            _grid.RemoveChild(tile.Button);
            tile.Button.QueueFree();
        }
        _tiles.Clear();
        _scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, 0);
        if (slots.Length == 0) return;

        var tileScene = ResourceLoader.Load<PackedScene>(ShopScenes + "BlackFlowSpireEmploySlot.tscn");
        var cardScene = ResourceLoader.Load<PackedScene>(CardScene);
        for (var index = 0; index < slots.Length; index++)
        {
            var position = index;
            var card = CardModel.FromSerializable(BlackFlowSpireStashedTicketService.ReadCard(slots[index].Card));
            card.Owner = player;
            var tile = tileScene.Instantiate<Button>();
            _grid.AddChild(tile);
            var preview = tile.GetNode<Control>("Preview");
            var cardNode = cardScene.Instantiate<NCard>();
            cardNode.Model = card;
            preview.AddChild(cardNode);
            cardNode.Position = Vector2.Zero;
            cardNode.Scale = Vector2.One * 0.235f;
            cardNode.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            tile.Pressed += () => Select(position);
            var detail = tile.GetNode<Button>("Detail");
            detail.Pressed += () => Inspect(card);
            tile.GuiInput += input =>
            {
                if (input is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false })
                {
                    tile.AcceptEvent();
                    Inspect(card);
                }
            };
            _tiles.Add(new(tile, card, tile.GetNode<Label>("Title"), tile.GetNode<Label>("Price/Amount"),
                tile.GetNode<Label>("Status"), tile.GetNode<Control>("Price/Gold"), preview, tile.GetNode<Control>("Selection"),
                tile.GetNode<Control>("CantAfford"), detail));
        }
    }

    private void Select(int index)
    {
        if (!_interactive || _refreshLayer.Visible || _leaveLayer.Visible
            || _stock?.Candidates.GetValueOrDefault(player.NetId) is not { } slots || index >= slots.Length)
            return;
        var slot = slots[index];
        if (_selected == index)
        {
            _selected = null;
            _message = PickDialogue("cancel", 3);
        }
        else if (BlackFlowSpireEmployRules.CanHire(_stock, slot, player.Gold,
            BlackFlowSpireCollectibleService.GetInventory(state)))
        {
            _selected = index;
            _message = PickDialogue("select", 8);
        }
        else _message = slot.Hired ? "hired" : _stock.RemainingHires == 0 ? "hire_limit" : PickDialogue("unaffordable", 3);
        UpdateView();
    }

    private void Inspect(CardModel card)
    {
        if (!_refreshLayer.Visible && !_leaveLayer.Visible) NGame.Instance?.GetInspectCardScreen().Open([card], 0);
    }

    private void OpenRefresh()
    {
        if (_refresh.Disabled || _stock == null || _leaveLayer.Visible) return;
        _refreshQuote = BlackFlowSpireEmployRules.RefreshGold(_stock);
        _content.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        _refreshLayer.Show();
        _refreshCancel.GrabFocus();
        UpdateView();
    }

    private void CloseRefresh()
    {
        if (!_refreshLayer.Visible) return;
        _refreshQuote = null;
        _refreshLayer.Hide();
        _content.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        DefaultFocus?.GrabFocus();
    }

    private void SetLeaveConfirmation(bool show)
    {
        if (_busy || show && !_canLeave || _leaveRequested == show) return;
        _leaveRequested = show;
        _leaveMenuSettled = false;
        _leaveConfirm.Disabled = true;
        if (show) _message = PickDialogue("cancel", 3);
        _content.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        _scene.Call("show_leave_confirmation", show);
    }

    private void OnLeaveTransitionFinished(bool show)
    {
        _leaveMenuSettled = show;
        if (!show) _content.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        UpdateView();
        (_leave.Disabled || show ? DefaultFocus : _leave)?.GrabFocus();
    }

    private async Task Submit(BlackFlowSpireTeamAction action)
    {
        if (_busy) return;
        var index = _selected ?? -1;
        var refreshes = _displayedRefreshes;
        var card = action == BlackFlowSpireTeamAction.EmployHire ? _tiles.ElementAtOrDefault(index)?.Card : null;
        _busy = true;
        _leaveConfirm.Disabled = true;
        UpdateView();
        try
        {
            var success = await BlackFlowSpireRuntime.SubmitEmploy(action, index, refreshes);
            if (!IsInsideTree()) return;
            if (action == BlackFlowSpireTeamAction.EmployRefresh) CloseRefresh();
            if (success)
            {
                _selected = null;
                _hiredCard = card;
                _message = card == null ? PickDialogue("enter", 8) : PickDialogue("confirm", 3);
            }
            else _message = "action_failed";
        }
        finally
        {
            _busy = false;
            if (IsInsideTree())
            {
                UpdateView();
                if (GetViewport().GuiGetFocusOwner() == null) DefaultFocus?.GrabFocus();
            }
        }
    }

    private string PickDialogue(string group, int count)
    {
        var previous = _lastDialogue.GetValueOrDefault(group, -1);
        var next = count <= 1 ? 1 : Random.Shared.Next(1, count + 1);
        if (count > 1 && next == previous) next = (next % count) + 1;
        _lastDialogue[group] = next;
        return $"dialogue.{group}.{next}";
    }

    private static string Text(string key, params (string Name, object Value)[] variables) =>
        BlackFlowSpireText.Get("UI.EMPLOY." + key, variables);

    private static void SetArt(Control control, bool active)
    {
        control.GetNode<Control>("Available").Visible = active;
        control.GetNode<Control>("Unavailable").Visible = !active;
    }
}
