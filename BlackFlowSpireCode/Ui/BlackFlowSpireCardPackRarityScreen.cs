using BlackFlowSpire.Combat;
using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using static BlackFlowSpire.Ui.BlackFlowSpireBattleSettlementArt;

namespace BlackFlowSpire.Ui;

internal sealed partial class BlackFlowSpireCardPackRarityScreen(Player player, string packKey,
    IReadOnlyList<(CardRarity? Rarity, int Cost)> choices, IReadOnlySet<CardRarity> available,
    int? openedOption, CardModel cardStyle, bool canStash) : Control, IOverlayScreen
{
    private const float CardWidth = 226;
    private const float CardHeight = 304;
    private const float CardSpacing = 292;
    private const string HopeIconPath = "res://BlackFlowSpire/Images/Ui/TopBar/hope-icon.png";
    private readonly TaskCompletionSource<int?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<ChoiceView> _cards = [];
    private Control _canvas = null!;
    private Control _hopeBar = null!;
    private ShaderMaterial _cardTint = null!;
    private NChoiceSelectionSkipButton _back = null!;
    private BlackFlowSpireHope? _shownHope;
    private Button? _stash;
    private Control? _stashDialog;
    private BlackFlowSpireHope PlayerHope => BlackFlowSpireGenerationService.GetHopeStatus((RunState)player.RunState, player.NetId);

    private sealed record ChoiceView(int Index, Button Button, MegaLabel Title, Label Cost);

    public NetScreenType ScreenType => NetScreenType.CardSelection;
    public bool UseSharedBackstop => true;
    public Control? DefaultFocusedControl => _stashDialog?.GetNode<Button>("Cancel")
        ?? (Control?)_cards.FirstOrDefault(card => !card.Button.Disabled)?.Button ?? _back;

    public static async Task<int?> Choose(Player player, string packKey,
        IReadOnlyList<(CardRarity? Rarity, int Cost)> choices, IReadOnlySet<CardRarity> available,
        int? openedOption, CardModel cardStyle, bool canStash = false, Control? embeddedIn = null)
    {
        var stack = NOverlayStack.Instance;
        if (embeddedIn == null && stack == null) return null;
        var screen = new BlackFlowSpireCardPackRarityScreen(player, packKey, choices, available, openedOption, cardStyle, canStash)
        {
            Name = "BlackFlowSpireCardPackRarity"
        };
        if (embeddedIn == null) stack!.Push(screen);
        else
        {
            embeddedIn.AddChild(screen);
            screen.AfterOverlayShown();
            screen.DefaultFocusedControl?.GrabFocus();
        }
        var result = await screen._result.Task;
        if (GodotObject.IsInstanceValid(screen) && screen.IsInsideTree() && !screen.IsQueuedForDeletion())
        {
            if (embeddedIn == null) stack!.Remove(screen);
            else
            {
                screen.Hide();
                screen.QueueFree();
            }
        }
        return result;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        _canvas = new Control { Name = "Canvas", Size = DesignSize, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_canvas);
        if (GetParent() is BlackFlowSpireStashedTicketUseView)
            Rect(_canvas, new Color("141b1c"), 0, 0, DesignSize.X, DesignSize.Y);
        var banner = ResourceLoader.Load<PackedScene>("res://scenes/ui/common_banner.tscn").Instantiate<NCommonBanner>();
        AddChild(banner);
        banner.AnimateIn();

        _hopeBar = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Ui/BlackFlowSpireHopeBar.tscn").Instantiate<Control>();
        _hopeBar.Size = new(368, 27);
        _hopeBar.Set("fill_start", 92.5);
        _hopeBar.Set("fill_length", 172.0);
        AddChild(_hopeBar);
        var hopeTitle = Label(_hopeBar, "", 47, 0, 43, 27, 17, Hope);
        Resized += Layout;
        Layout();

        _cardTint = new ShaderMaterial
        {
            Shader = ResourceLoader.Load<Shader>("res://BlackFlowSpire/Shaders/Ui/BlackFlowSpire_pack_rarity.gdshader")
        };
        var nativeCard = PreloadManager.Cache.GetScene("res://scenes/cards/card.tscn").Instantiate();
        try
        {
            var nativeTitle = nativeCard.GetNode<MegaLabel>("%TitleLabel");
            var indices = Enumerable.Range(0, choices.Count)
                .Where(index => choices[index].Rarity is not { } rarity || available.Contains(rarity)).ToArray();
            for (var slot = 0; slot < indices.Length; slot++)
            {
                var center = DesignSize.X / 2 + (slot - (indices.Length - 1) * 0.5f) * CardSpacing;
                _cards.Add(BuildCard(indices[slot], center, nativeTitle));
            }
        }
        finally
        {
            nativeCard.Free();
        }
        _back = ResourceLoader.Load<PackedScene>("res://scenes/ui/choice_selection_skip_button.tscn")
            .Instantiate<NChoiceSelectionSkipButton>();
        _back.FocusMode = FocusModeEnum.All;
        AddChild(_back);
        _back.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => _result.TrySetResult(null)));
        _back.AnimateIn();
        if (canStash)
        {
            _stash = BlackFlowSpireStashedTicketUi.Scene<Button>("StashTicketButton");
            _stash.Position = new(DesignSize.X - 281, DesignSize.Y - 109);
            _canvas.AddChild(_stash);
            _stash.Pressed += OpenStashDialog;
            var sheen = (Control)_stash.GetNode<Control>("Available").Duplicate(0);
            sheen.MouseFilter = MouseFilterEnum.Ignore;
            sheen.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
            _stash.AddChild(sheen);
            var loop = BlackFlowSpirePresentationClip.Load("stashed-ticket", "loop_ticket");
            loop.Play(_stash, time =>
            {
                sheen.Modulate = new(1, 1, 1, loop.Sample("fx", "m_Color.a", time));
            }).SetLoops();
        }
        void RefreshText()
        {
            banner.label.SetTextAutoSize(BlackFlowSpireText.Get(packKey + ".title"));
            hopeTitle.Text = RarityText("hope");
            _back.GetNode<MegaLabel>("Label").SetTextAutoSize(RarityText("back"));
            RefreshOptions(PlayerHope);
            RefreshStash();
            BindStashDialog();
        }
        RefreshText();
        BlackFlowSpireLocalization.RefreshWithLocale(this, RefreshText);
    }

    private void Layout()
    {
        var factor = Math.Min(Size.X / DesignSize.X, Size.Y / DesignSize.Y);
        _canvas.Scale = Vector2.One * factor;
        _canvas.Position = (Size - DesignSize * factor) / 2;
        _hopeBar.Scale = Vector2.One * factor;
        _hopeBar.Position = new(Size.X - (_hopeBar.Size.X + 28) * factor, 114 * factor);
        if (_stashDialog != null) BlackFlowSpireStashedTicketUi.Fit(_stashDialog, Size);
    }

    private int StashedCount => BlackFlowSpireStashedTicketService.For((RunState)player.RunState, player.NetId).Count;

    private void RefreshStash()
    {
        if (_stash == null) return;
        var count = StashedCount;
        var full = count >= BlackFlowSpireStashedTickets.Capacity;
        var title = BlackFlowSpireStashedTicketUi.Text("stash");
        _stash.Disabled = full;
        _stash.GetNode<Control>("Available").Visible = !full;
        _stash.GetNode<Control>("Full").Visible = full;
        _stash.GetNode<Label>("Title").Text = title;
        _stash.GetNode<Label>("Count").Text = full ? BlackFlowSpireStashedTicketUi.Text("full") : BlackFlowSpireStashedTicketUi.Count(count);
        _stash.TooltipText = full ? BlackFlowSpireStashedTicketUi.Text("full") : title;
        BlackFlowSpireStashedTicketUi.Configure(_stash, title);
        if (!full) _stash.FocusNeighborLeft = _back.GetPath();
        _back.FocusNeighborRight = full ? _back.GetPath() : _stash.GetPath();
    }

    private void OpenStashDialog()
    {
        if (_stashDialog != null || StashedCount >= BlackFlowSpireStashedTickets.Capacity) return;
        var dialog = BlackFlowSpireStashedTicketUi.Scene<Control>("StashTicketDialog");
        _stashDialog = dialog;
        AddChild(dialog);
        _canvas.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        _canvas.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Disabled;
        _back.Disable();
        BlackFlowSpireStashedTicketUi.Fit(dialog, Size);
        var cancel = dialog.GetNode<Button>("Cancel");
        var confirm = dialog.GetNode<Button>("Confirm");
        cancel.Pressed += CloseStashDialog;
        dialog.GetNode<Button>("Backdrop").Pressed += CloseStashDialog;
        confirm.Pressed += () =>
        {
            if (StashedCount < BlackFlowSpireStashedTickets.Capacity)
                _result.TrySetResult(BlackFlowSpireBattleCardPackReward.StashOption);
        };
        cancel.FocusNeighborRight = confirm.GetPath();
        confirm.FocusNeighborLeft = cancel.GetPath();
        BindStashDialog();
        PlayStashDialogEntry(dialog);
        cancel.GrabFocus();
    }

    private static void PlayStashDialogEntry(Control dialog)
    {
        // Timing and content offsets come from popup_stash_ticket.
        var tween = dialog.CreateTween().SetParallel();
        Fade("Scrim", 0, 0.3333);
        foreach (var node in new[] { "TicketIcon", "TicketTitle", "Line", "TicketDescription" })
        {
            Fade(node, 0.1667, 0.8333);
            var control = dialog.GetNode<Control>(node);
            var y = control.Position.Y;
            control.Position = new(control.Position.X, y + 51.8618f);
            var shift = dialog.CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            shift.TweenInterval(0.1667);
            shift.TweenProperty(control, "position:y", y + 11.3489f, 0.2);
            shift.TweenProperty(control, "position:y", y, 0.4667);
        }
        foreach (var node in new[] { "Title", "TitleLeft", "TitleRight", "Tip" })
            Fade(node, 0.1667, 0.8333);
        foreach (var node in new[] { "TicketBackdrop", "Cancel", "Confirm", "Count" })
            Fade(node, 0.1667, 0.5);
        Fade("GoldDecoration", 0.3333, 0.8333);
        Fade("TreeGlow", 0.3333, 1);
        Fade("Bird1", 0.4667, 1.1333);
        Fade("Bird2", 0.6333, 1.3);
        Fade("Bird3", 0.3333, 1);
        Fade("Bird4", 0.8, 1.4667);
        var clip = BlackFlowSpirePresentationClip.Load("stashed-ticket", "popup_stash_ticket");
        var figureNumbers = new[] { 1, 2, 3, 4, 5, 6 };
        var birdNumbers = new[] { 1, 2, 3, 4 };
        clip.Play(dialog, time =>
        {
            foreach (var index in figureNumbers)
            {
                var figure = dialog.GetNode<Control>($"Figure{index}");
                var red = clip.Sample($"panel_bg/group_man_front/root ({index})/body", "m_Color.r", time);
                figure.SelfModulate = new(red, figure.SelfModulate.G, figure.SelfModulate.B, figure.SelfModulate.A);
            }
            foreach (var index in birdNumbers)
            {
                var bird = dialog.GetNode<Control>($"Bird{index}");
                var red = clip.Sample($"panel_content/group_deco/root_bird/bird ({index})", "m_Color.r", time);
                bird.SelfModulate = new(red, bird.SelfModulate.G, bird.SelfModulate.B, bird.SelfModulate.A);
            }
        });

        void Fade(string path, double start, double end)
        {
            var node = dialog.GetNode<Control>(path);
            var initial = node.Modulate;
            node.Modulate = new(initial, 0);
            tween.TweenProperty(node, "modulate:a", initial.A, end - start).SetDelay(start);
        }
    }

    private void BindStashDialog()
    {
        if (_stashDialog is not { } dialog) return;
        dialog.GetNode<Label>("Title").Text = BlackFlowSpireStashedTicketUi.Text("confirm_title");
        dialog.GetNode<Label>("Tip").Text = BlackFlowSpireStashedTicketUi.Text("confirm_tip");
        dialog.GetNode<Label>("TicketTitle").Text = BlackFlowSpireText.Get(packKey + ".title");
        dialog.GetNode<Label>("TicketDescription").Text = BlackFlowSpireText.Get(packKey + ".description");
        dialog.GetNode<Label>("Count").Text = BlackFlowSpireStashedTicketUi.Text("count_after",
            ("Count", BlackFlowSpireStashedTicketUi.Count(StashedCount + 1)));
        foreach (var (path, key) in new[] { ("Cancel", "cancel"), ("Confirm", "stash") })
        {
            var button = dialog.GetNode<Button>(path);
            var text = BlackFlowSpireStashedTicketUi.Text(key);
            button.GetNode<Label>("Text").Text = text;
            BlackFlowSpireStashedTicketUi.Configure(button, text);
        }
    }

    private void CloseStashDialog()
    {
        if (_stashDialog is not { } dialog) return;
        _stashDialog = null;
        dialog.Hide();
        dialog.QueueFree();
        _canvas.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        _canvas.MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Inherited;
        _back.Enable();
        _stash?.GrabFocus();
    }

    private ChoiceView BuildCard(int index, float center, MegaLabel nativeTitle)
    {
        var (accent, outline) = choices[index].Rarity switch
        {
            CardRarity.Uncommon => (new Color("76c8ff"), StsColors.cardTitleOutlineUncommon),
            CardRarity.Rare => (new Color("ffd35b"), StsColors.cardTitleOutlineRare),
            _ => (Colors.White, StsColors.cardTitleOutlineCommon)
        };
        var button = new Button
        {
            Name = $"Rarity{index}", Position = new(center - CardWidth / 2, 316), Size = new(CardWidth, CardHeight),
            PivotOffset = new(CardWidth / 2, CardHeight / 2)
        };
        BlackFlowSpireMapAssets.ClearButtonStyle(button);
        button.AddThemeStyleboxOverride("focus", BlackFlowSpireTheme.Box(Colors.Transparent, accent.Lightened(0.2f), 3));
        _canvas.AddChild(button);

        void AddFrame(Texture2D texture, float x, float y, float width, float height)
        {
            var part = AddImage(button, texture, x, y, width, height);
            part.Material = _cardTint;
            part.SelfModulate = accent;
        }
        AddFrame(cardStyle.Frame, 0, 0, CardWidth, CardHeight);
        Rect(button, accent.Darkened(0.88f), 17, 49, CardWidth - 34, 147);
        AddImage(button, "draft", 47, 52, CardWidth - 94, 141, true);
        AddFrame(cardStyle.PortraitBorder, 8, 39, CardWidth - 16, 169);
        AddFrame(cardStyle.BannerTexture, -10, 12, CardWidth + 20, 57);
        var title = new MegaLabel
        {
            Name = "TitleLabel", Position = new(14, 16), Size = new(CardWidth - 28, 36),
            MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center, MinFontSize = 12, MaxFontSize = 24
        };
        title.AddThemeFontOverride("font", nativeTitle.GetThemeFont("font"));
        title.AddThemeColorOverride("font_color", StsColors.cream);
        title.AddThemeColorOverride("font_outline_color", outline);
        var outlineScale = (float)title.MaxFontSize / nativeTitle.MaxFontSize;
        var outlineSize = Mathf.RoundToInt(nativeTitle.GetThemeConstant("outline_size") * outlineScale);
        title.AddThemeConstantOverride("outline_size", Math.Max(2, outlineSize));
        button.AddChild(title);
        const float badgeWidth = 86, iconWidth = 38, badgeY = 215;
        var badgeX = (CardWidth - badgeWidth) / 2;
        Rect(button, new Color("242424"), badgeX, badgeY, badgeWidth, 30);
        Rect(button, new Color("7c4b00"), badgeX, badgeY, iconWidth, 30);
        AddImage(button, BlackFlowSpireMapAssets.Texture(HopeIconPath), badgeX + 5, badgeY + 2, 28, 26, true);
        var cost = Label(button, "", badgeX + iconWidth, badgeY, badgeWidth - iconWidth, 30, 23, Colors.White, HorizontalAlignment.Center);

        void Highlight(bool enabled)
        {
            var active = enabled && !button.Disabled;
            button.Scale = Vector2.One * (active ? 1.04f : 1);
            button.ZIndex = active ? 1 : 0;
        }
        button.MouseEntered += () => Highlight(true);
        button.MouseExited += () => Highlight(button.HasFocus());
        button.FocusEntered += () => Highlight(true);
        button.FocusExited += () => Highlight(button.IsHovered());
        button.Pressed += () =>
        {
            if (!button.Disabled && (openedOption == index || choices[index].Cost <= PlayerHope.Balance))
                _result.TrySetResult(index);
        };
        return new(index, button, title, cost);
    }

    private void RefreshOptions(BlackFlowSpireHope hope)
    {
        if (hope != _shownHope)
            _hopeBar.Call("set_hope", hope.Balance, hope.Maximum, _shownHope.HasValue);
        _shownHope = hope;
        foreach (var card in _cards)
        {
            var (rarity, cost) = choices[card.Index];
            var price = openedOption == card.Index ? 0 : cost;
            var affordable = hope.Balance >= price;
            var locked = openedOption.HasValue && openedOption != card.Index;
            card.Title.SetTextAutoSize(rarity?.ToLocString().GetFormattedText() ?? RarityText("random"));
            card.Cost.Text = price.ToString();
            card.Button.Disabled = locked || !affordable;
            card.Button.Modulate = card.Button.Disabled ? new Color(0.72f, 0.72f, 0.72f, 0.75f) : Colors.White;
        }

        var enabled = _cards.Where(card => !card.Button.Disabled).Select(card => card.Button).ToArray();
        for (var index = 0; index < enabled.Length; index++)
        {
            var button = enabled[index];
            button.FocusNeighborLeft = enabled[(index + enabled.Length - 1) % enabled.Length].GetPath();
            button.FocusNeighborRight = enabled[(index + 1) % enabled.Length].GetPath();
            button.FocusNeighborTop = button.GetPath();
            button.FocusNeighborBottom = _back.GetPath();
        }
        _back.FocusNeighborTop = DefaultFocusedControl!.GetPath();
    }

    public override void _Process(double delta)
    {
        var hope = PlayerHope;
        if (hope != _shownHope) RefreshOptions(hope);
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!IsVisibleInTree() || ActiveScreenContext.Instance.GetCurrentScreen() is not Control active
            || !ReferenceEquals(active, this) && !active.IsAncestorOf(this)) return;
        if (input.IsActionPressed(MegaInput.cancel) || input.IsActionPressed(MegaInput.back))
        {
            if (_stashDialog != null) CloseStashDialog();
            else _result.TrySetResult(null);
        }
        else if (input.IsActionPressed(MegaInput.select) && GetViewport().GuiGetFocusOwner() is Button button
            && !button.Disabled && (_cards.Any(card => card.Button == button) || button == _stash
                || _stashDialog?.IsAncestorOf(button) == true))
            button.EmitSignal(BaseButton.SignalName.Pressed);
        else return;
        GetViewport().SetInputAsHandled();
    }

    private static string RarityText(string key) => BlackFlowSpireText.Get("UI.CARD_PACK_RARITY." + key);

    public void AfterOverlayOpened() { }
    public void AfterOverlayClosed()
    {
        _result.TrySetResult(null);
        QueueFree();
    }
    public void AfterOverlayShown()
    {
        Show();
        _back.Enable();
    }

    public void AfterOverlayHidden()
    {
        _back.Disable();
        Hide();
    }
    public override void _ExitTree() => _result.TrySetResult(null);
}
