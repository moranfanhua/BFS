using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Ui;

internal partial class BlackFlowSpirePortalUi(RunState state, NMapScreen screen) : Node
{
    public override void _Process(double delta)
    {
        if (!BlackFlowSpireRuntime.CanContinueRun || !ReferenceEquals(BlackFlowSpireRuntime.State, state)
            || BlackFlowSpireRuntime.IsTraveling || !screen.IsOpen || !screen.IsVisibleInTree()
            || NModalContainer.Instance is not { OpenModal: null } container) return;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        if (BlackFlowSpirePortalRules.IsPending(map, progress))
            container.Add(new BlackFlowSpirePortalScreen(state, screen), showBackstop: false);
    }

    public static void ShowStepZero(Control parent, NMapScreen screen, RunState state) =>
        parent.AddChild(new BlackFlowSpirePortalStepZeroLayer(state, screen) { Name = "BlackFlowSpirePortalStepZeroLayer" });

    public static void Dismiss(NMapScreen screen)
    {
        if (NModalContainer.Instance is { OpenModal: BlackFlowSpirePortalScreen portal } container
            && ReferenceEquals(portal.Screen, screen)) container.Clear();
    }

    public static void DismissStepZero(NMapScreen screen)
    {
        if (NModalContainer.Instance is { OpenModal: BlackFlowSpirePortalStepZeroNotice notice } container
            && notice.BelongsTo(screen)) container.Clear();
    }
}

internal partial class BlackFlowSpirePortalScreen(RunState state, NMapScreen screen) : Control, IScreenContext
{
    private const string Key = "UI.PORTAL.";
    private BlackFlowSpireEventView _view = null!;
    private readonly List<int> _actions = [];
    private BlackFlowSpirePortalStage? _stage;
    private bool _submitting;
    private bool _focused;

    public NMapScreen Screen => screen;
    public NetScreenType ScreenType => NetScreenType.Room;
    public Control? DefaultFocusedControl => _submitting ? null
        : _stage is BlackFlowSpirePortalStage.NoPart or BlackFlowSpirePortalStage.Declined
            ? _view?.LeaveButton
            : _view?.GetChoice(0);

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        FitViewport();
        MouseFilter = MouseFilterEnum.Stop;
        _view = new BlackFlowSpireEventView(this, Choose, () => Submit(BlackFlowSpirePortalRules.ActionLeave));
        if (BlackFlowSpireTeam.IsOnline && BlackFlowSpireTeam.CanOperate) AddChild(new BlackFlowSpireTeamMapStatus(state));
        BlackFlowSpireLocalization.RefreshWithLocale(this, Refresh);
        Refresh();
    }

    public override void _Process(double delta)
    {
        if (!BlackFlowSpireRuntime.CanContinueRun || !ReferenceEquals(BlackFlowSpireRuntime.State, state)
            || !GodotObject.IsInstanceValid(screen) || !screen.IsOpen)
        {
            BlackFlowSpirePortalUi.Dismiss(screen);
            return;
        }
        FitViewport();
        var busy = _submitting || BlackFlowSpireRuntime.IsTraveling;
        _view.SetBusy(busy);
        var current = CurrentPortal();
        if (!busy && current != null && _stage != current.Stage) Refresh();
        if (!_focused && DefaultFocusedControl is Button { Disabled: false } button)
        {
            _focused = true;
            button.GrabFocus();
        }
    }

    private void FitViewport()
    {
        var area = GetViewportRect();
        var inverse = (GetParent() as Control)?.GetGlobalTransformWithCanvas().AffineInverse() ?? Transform2D.Identity;
        Position = inverse * area.Position;
        Size = inverse * area.End - Position;
    }

    private BlackFlowSpirePortalProgress? CurrentPortal() =>
        BlackFlowSpireGenerationService.GetProgress(state).PortalProgress;

    private void Refresh()
    {
        var portal = CurrentPortal();
        if (portal == null) return;
        var engine = BlackFlowSpireGenerationService.GetEngine(state);
        var descriptionKey = portal.Stage switch
        {
            BlackFlowSpirePortalStage.Paid => Key + "paid",
            BlackFlowSpirePortalStage.NoPart => Key + "no_part",
            BlackFlowSpirePortalStage.Declined => Key + "declined",
            _ => Key + "entry." + portal.FogColor
        };
        _view.SetStory(BlackFlowSpireEventView.LoadTexture("pic_rogue_6_23"),
            BlackFlowSpireText.Get(Key + "title"), BlackFlowSpireText.Get(descriptionKey));

        _actions.Clear();
        if (portal.Stage is BlackFlowSpirePortalStage.NoPart or BlackFlowSpirePortalStage.Declined)
        {
            _view.ShowResult(BlackFlowSpireText.Get(Key + "leave"));
        }
        else if (portal.Stage == BlackFlowSpirePortalStage.Paid)
        {
            var options = new List<BlackFlowSpireEventOption>
            {
                new(BlackFlowSpireText.Get(Key + "choice_4.title"),
                    BlackFlowSpireText.Get(Key + "choice_4.description"),
                    BlackFlowSpireEventView.LoadTexture("zone_end"))
            };
            _actions.Add(BlackFlowSpirePortalRules.ActionTeleport);
            _view.SetOptions(options);
        }
        else
        {
            var options = new List<BlackFlowSpireEventOption>();
            var offered = portal.OfferedPartIds
                .Select(id => engine.Parts.FirstOrDefault(part => part.Id == id && part.RemainingUses > 0))
                .Where(part => part != null)
                .Cast<BlackFlowSpireProcessedPart>()
                .Take(BlackFlowSpirePortalRules.MaximumPartChoices)
                .ToList();

            if (offered.Count > 0)
            {
                for (var index = 0; index < offered.Count; index++)
                {
                    var part = offered[index];
                    var slot = index + 1;
                    var partName = BlackFlowSpirePartsUi.Title(part.Kind);
                    options.Add(new(
                        BlackFlowSpireText.Get(Key + $"choice_{slot}.title"),
                        BlackFlowSpireText.Get(Key + "pay_description", ("PartName", partName)),
                        LoadPartIcon(part.Kind)));
                    _actions.Add(part.Id);
                }
            }
            else
            {
                options.Add(new(
                    BlackFlowSpireText.Get(Key + "choice_5.title"),
                    BlackFlowSpireText.Get(Key + "choice_5.description"),
                    BlackFlowSpireEventView.LoadTexture("unknown")));
                _actions.Add(BlackFlowSpirePortalRules.ActionNoPart);
            }

            options.Add(new(
                BlackFlowSpireText.Get(Key + "choice_6.title"),
                BlackFlowSpireText.Get(Key + "choice_6.description"),
                BlackFlowSpireEventView.LoadTexture("leave")));
            _actions.Add(BlackFlowSpirePortalRules.ActionDecline);
            _view.SetOptions(options);
        }

        if (_stage != portal.Stage)
        {
            _view.ResetSelection();
            _focused = false;
        }
        _stage = portal.Stage;
    }

    private static Texture2D LoadPartIcon(BlackFlowSpireProcessedPartKind kind)
    {
        var iconId = BlackFlowSpireShopParts.IconId(kind);
        var path = $"res://BlackFlowSpire/Images/Parts/{iconId}.png";
        return ResourceLoader.Exists(path)
            ? ResourceLoader.Load<Texture2D>(path)
            : BlackFlowSpireEventView.LoadTexture("scrap_drop");
    }

    private void Choose(int index)
    {
        if (index >= 0 && index < _actions.Count) Submit(_actions[index]);
    }

    private void Submit(int argument)
    {
        if (_submitting || BlackFlowSpireRuntime.IsTraveling || !BlackFlowSpireTeam.CanTravel(state)) return;
        _submitting = true;
        _view.SetBusy(true);
        TaskHelper.RunSafely(SubmitAsync(argument));
    }

    private async Task SubmitAsync(int argument)
    {
        try
        {
            await BlackFlowSpireRuntime.ResolvePortal(argument);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(this))
            {
                _submitting = false;
                _focused = false;
                Refresh();
            }
        }
    }
}

internal partial class BlackFlowSpirePortalStepZeroLayer(RunState state, NMapScreen screen) : Control
{
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
    }

    public override void _Process(double delta)
    {
        if (!BlackFlowSpireRuntime.CanContinueRun || !ReferenceEquals(BlackFlowSpireRuntime.State, state)
            || !screen.IsOpen || !screen.IsVisibleInTree()) return;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        if (!BlackFlowSpirePortalRules.IsStepZeroPending(map, progress)) return;
        if (NModalContainer.Instance is { OpenModal: null } container)
            container.Add(new BlackFlowSpirePortalStepZeroNotice(state, screen) { Name = "BlackFlowSpirePortalStepZeroNotice" }, false);
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton) AcceptEvent();
    }
}

internal partial class BlackFlowSpirePortalStepZeroNotice(RunState state, NMapScreen screen) : Control, IScreenContext
{
    private Button? _confirm;
    private bool _focused;
    private bool _submitting;

    public Control? DefaultFocusedControl => _confirm is { Disabled: false } ? _confirm : null;
    internal bool BelongsTo(NMapScreen map) => ReferenceEquals(screen, map);
    private bool HasValidRunContext => BlackFlowSpireRuntime.CanContinueRun
        && ReferenceEquals(BlackFlowSpireRuntime.State, state)
        && GodotObject.IsInstanceValid(screen) && screen.IsOpen;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        var view = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/Portal/BlackFlowSpirePortalStepZeroNotice.tscn").Instantiate<Control>();
        AddChild(view);
        BlackFlowSpireLocalization.BindStaticText(view);
        _confirm = view.GetNode<Control>("%Artwork").GetNode<Button>("%ConfirmLeavePortal");
        _confirm.Pressed += Confirm;
        BlackFlowSpireLocalization.RefreshWithLocale(this, () =>
        {
            if (GodotObject.IsInstanceValid(view)) BlackFlowSpireLocalization.BindStaticText(view);
        });
        PlayLeaveTreeholeSound();
        Entry.Logger.Info("[BlackFlowSpire] Portal step-zero notice opened.");
    }

    private void PlayLeaveTreeholeSound()
    {
        const string path = "res://BlackFlowSpire/Audio/g_ui_leavetreehole_rl6.wav";
        if (!ResourceLoader.Exists(path)) return;
        var stream = ResourceLoader.Load<AudioStream>(path);
        if (stream == null) return;
        var settings = SaveManager.Instance.SettingsSave;
        var player = new AudioStreamPlayer { Stream = stream, VolumeLinear = settings.VolumeMaster * settings.VolumeSfx };
        AddChild(player);
        player.Play();
    }

    public override void _Process(double delta)
    {
        if (!HasValidRunContext)
        {
            if (ReferenceEquals(NModalContainer.Instance?.OpenModal, this)) NModalContainer.Instance.Clear();
            return;
        }
        if (!_focused && _confirm is { Disabled: false })
        {
            _focused = true;
            _confirm.GrabFocus();
            ActiveScreenContext.Instance.Update();
        }
    }

    private void Confirm()
    {
        if (_submitting || !HasValidRunContext || !BlackFlowSpireTeam.CanTravel(state)) return;
        _submitting = true;
        if (_confirm != null) _confirm.Disabled = true;
        TaskHelper.RunSafely(BlackFlowSpireRuntime.ConfirmPortalStepZero());
    }
}
