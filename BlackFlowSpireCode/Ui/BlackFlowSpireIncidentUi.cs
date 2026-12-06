using BlackFlowSpire.Integration;
using BlackFlowSpire.Map.Collectibles;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui;

internal sealed partial class BlackFlowSpireIncidentUi(RunState state, NMapScreen screen, int nodeId) : Node
{
    public override void _Process(double delta)
    {
        if (!BlackFlowSpireRuntime.CanContinueRun || !ReferenceEquals(BlackFlowSpireRuntime.State, state)
            || state.CurrentRoom is not MapRoom || BlackFlowSpireRuntime.IsTraveling || !screen.IsOpen || !screen.IsVisibleInTree()
            || NModalContainer.Instance is not { OpenModal: null } container) return;
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        if (progress.PendingNodeId == nodeId && progress.IncidentProgress != null)
            container.Add(new BlackFlowSpireIncidentScreen(state, screen, nodeId), showBackstop: false);
    }

    internal static void Dismiss(NMapScreen screen)
    {
        if (NModalContainer.Instance is { OpenModal: BlackFlowSpireIncidentScreen incident } container
            && ReferenceEquals(incident.Screen, screen)) container.Clear();
    }
}

internal sealed partial class BlackFlowSpireIncidentScreen(RunState state, NMapScreen screen, int nodeId) : Control, IScreenContext
{
    private BlackFlowSpireEventView _view = null!;
    private BlackFlowSpireIncidentProgress? _shown;
    private IncidentChoice[] _choices = [];
    private int _firstEnabled = -1;
    private bool _submitting;
    private bool _focused;

    internal NMapScreen Screen => screen;
    public NetScreenType ScreenType => NetScreenType.Room;

    public Control? DefaultFocusedControl
    {
        get
        {
            if (_view == null || IsBusy) return null;
            return _choices.Length == 0 ? _view.LeaveButton : _view.GetChoice(_firstEnabled);
        }
    }

    private bool IsBusy => _submitting || BlackFlowSpireRuntime.IsTraveling || !BlackFlowSpireTeam.CanTravel(state);

    public override void _Ready()
    {
        FitViewport();
        MouseFilter = MouseFilterEnum.Stop;
        _view = new BlackFlowSpireEventView(this, index => Submit(_choices[index].Id), () => Submit(BlackFlowSpireIncidentRules.Leave));
        if (BlackFlowSpireTeam.IsOnline) AddChild(new BlackFlowSpireTeamMapStatus(state));
        BlackFlowSpireLocalization.RefreshWithLocale(this, Refresh);
        Refresh();
        _view.SetBusy(IsBusy);
    }

    public override void _Process(double delta)
    {
        if (!BlackFlowSpireRuntime.CanContinueRun || !ReferenceEquals(BlackFlowSpireRuntime.State, state)
            || !GodotObject.IsInstanceValid(screen) || !screen.IsOpen || !screen.IsVisibleInTree())
        {
            NModalContainer.Instance?.ClearIfOpen(this);
            return;
        }
        FitViewport();
        // A team frame can replace the floor state while this modal stays visible.
        var data = BlackFlowSpireGenerationService.TeamData(state);
        var map = data.Maps[state.CurrentActIndex];
        var progress = data.Progress[state.CurrentActIndex];
        if (progress.PendingNodeId != nodeId || !BlackFlowSpireIncidentRules.IsPending(map, progress))
        {
            NModalContainer.Instance?.ClearIfOpen(this);
            return;
        }
        if (!BlackFlowSpireRuntime.IsTraveling && _shown != progress.IncidentProgress) Refresh();
        _view.SetBusy(IsBusy);
        if (!_focused && DefaultFocusedControl is Button { Disabled: false } focus)
        {
            focus.GrabFocus();
            _focused = true;
        }
    }

    private void FitViewport()
    {
        var area = GetViewportRect();
        var inverse = (GetParent() as Control)?.GetGlobalTransformWithCanvas().AffineInverse() ?? Transform2D.Identity;
        Position = inverse * area.Position;
        Size = inverse * area.End - Position;
    }

    private void Refresh()
    {
        var data = BlackFlowSpireGenerationService.TeamData(state);
        var progress = data.Progress[state.CurrentActIndex];
        if (progress.PendingNodeId != nodeId || progress.IncidentProgress is not { } incident) return;
        var map = data.Maps[state.CurrentActIndex];
        var definition = BlackFlowSpireIncidentRules.Get(incident.EventId);
        var destination = BlackFlowSpireIncidentRules.FindDestination(map, incident);
        _shown = incident;
        _focused = false;
        _view.ResetSelection();
        var background = ResourceLoader.Load<Texture2D>($"res://BlackFlowSpire/Images/Events/Incident/{definition.Background}.png");
        var key = definition.Id;
        _view.SetStory(background, Text($"{key}.title"), Text($"{key}.scene.{incident.Stage}"));
        _choices = BlackFlowSpireIncidentRules.Options(incident, destination, data.Engine.Collectibles);
        if (_choices.Length == 0)
        {
            _view.ShowResult(Text("leave"));
            return;
        }

        var options = _choices.Select(choice => new BlackFlowSpireEventOption(Text($"{key}.choice.{choice.Id}.title"),
            Text($"{key}.choice.{choice.Id}.description"), ChoiceIcon(choice),
            BlackFlowSpireRuntime.CanChooseIncident(state, map, progress, choice, destination))).ToArray();
        _firstEnabled = Array.FindIndex(options, option => option.Enabled);
        _view.SetOptions(options);
    }

    private static Texture2D ChoiceIcon(IncidentChoice choice) =>
        choice.Icon == "unknown" && BlackFlowSpireCollectibleCatalog.Find(choice.Reward.FixedCollectible) is { } collectible
            ? ResourceLoader.Load<Texture2D>(collectible.IconPath)
            : BlackFlowSpireEventView.LoadTexture(choice.Icon);

    private void Submit(int choice)
    {
        if (IsBusy) return;
        _submitting = true;
        _view.SetBusy(true);
        Callable.From(() => TaskHelper.RunSafely(SubmitAsync(choice))).CallDeferred();
    }

    private async Task SubmitAsync(int choice)
    {
        try { await BlackFlowSpireRuntime.ResolveIncident(state, choice); }
        finally
        {
            _submitting = false;
            _focused = false;
        }
    }

    private static string Text(string key) => BlackFlowSpireText.Get("UI.INCIDENT." + key);
}
