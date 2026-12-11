using BlackFlowSpire.Integration;
using BlackFlowSpire.Audio;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.Core.Nodes;

namespace BlackFlowSpire.Ui;

internal partial class BlackFlowSpireZoneEntryUi : CanvasLayer
{
    private Control _art = null!;
    private Control _frame = null!;
    private ColorRect _backdrop = null!;
    private ColorRect _veil = null!;
    private ColorRect _wipe = null!;
    private ShaderMaterial _wipeMaterial = null!;
    private AnimationPlayer _player = null!;
    private Viewport? _viewport;
    private bool _closing;

    public static void TryShow(int actIndex, bool playTransitionSound = false) =>
        TryShowFloor(BlackFlowSpireMapAssets.RegionNumber(actIndex), actIndex, null, playTransitionSound);

    public static void TryShowPortal(BlackFlowSpireMap portalMap, bool playTransitionSound = false) =>
        TryShowFloor(0, portalMap.ActIndex, portalMap, playTransitionSound);

    private static void TryShowFloor(int floor, int actIndex, BlackFlowSpireMap? explicitMap, bool playTransitionSound)
    {
        if (NRun.Instance is not { } run || !run.IsInsideTree()) return;
        BlackFlowSpireZoneEntryUi? overlay = null;
        try
        {
            var scenePath = $"res://BlackFlowSpire/Scenes/Map/ZoneEntry/ZoneEntry{floor:00}.tscn";
            var scene = ResourceLoader.Load<PackedScene>(scenePath)
                ?? throw new InvalidOperationException("Zone entry scene unavailable: " + scenePath);
            overlay = new BlackFlowSpireZoneEntryUi
            {
                Name = "BlackFlowSpireZoneEntry", Layer = 50, ProcessMode = ProcessModeEnum.Always,
                _art = scene.Instantiate<Control>()
            };
            run.GetNodeOrNull<BlackFlowSpireZoneEntryUi>("BlackFlowSpireZoneEntry")?.Free();
            var map = explicitMap ?? (BlackFlowSpireRuntime.State is { } state && state.CurrentActIndex == actIndex
                ? BlackFlowSpireGenerationService.GetOrGenerate(state)
                : null);
            overlay.ShowOver(run, floor, map);
            if (playTransitionSound) BlackFlowSpireUiSound.Play(overlay, "g_ui_crostage_rl6");
            Entry.Logger.Info($"[BlackFlowSpire] Zone entry: floor={floor}");
        }
        catch (Exception error)
        {
            overlay?.Free();
            Entry.Logger.Error($"[BlackFlowSpire] Zone entry unavailable for floor {floor}: {error}");
        }
    }

    private void BindText(int floor)
    {
        var title = _art.GetNode<Label>("panel_content/text_name/text_name/Graphic");
        var description = _art.GetNode<Label>("panel_content/text_desc/Graphic");
        title.Text = BlackFlowSpireText.Get($"UI.ZONE_ENTRY.{floor:00}.title");
        description.Text = BlackFlowSpireText.Get($"UI.ZONE_ENTRY.{floor:00}.description");
    }

    private void ShowOver(NRun run, int floor, BlackFlowSpireMap? map)
    {
        var surface = new Control { MouseFilter = Control.MouseFilterEnum.Stop, ClipContents = true };
        _frame = new Control { Size = _art.Size, MouseFilter = Control.MouseFilterEnum.Ignore };
        _backdrop = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        _veil = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        _wipeMaterial = new ShaderMaterial
        {
            Shader = ResourceLoader.Load<Shader>("res://BlackFlowSpire/Shaders/Map/BlackFlowSpire_zone_entry_wipe.gdshader")
        };
        _wipeMaterial.SetShaderParameter("wipe_mask", ResourceLoader.Load<Texture2D>(
            "res://BlackFlowSpire/Images/Map/Topia/Transition/zone-wipe-mask.png"));
        _wipe = new ColorRect { Material = _wipeMaterial, Size = _art.Size, PivotOffset = _art.Size / 2,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(surface);
        surface.AddChild(_backdrop);
        surface.AddChild(_frame);
        _frame.AddChild(_art);
        _frame.AddChild(_wipe);
        surface.AddChild(_veil);
        BindText(floor);
        run.AddChild(this);
        foreach (var control in new Control[] { surface, _backdrop, _veil })
            control.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _viewport = GetViewport();
        _viewport.SizeChanged += Resize;
        Resize();

        _player = _art.GetNode<AnimationPlayer>("AnimationPlayer");
        _player.Play("enter");
        _player.Advance(0);
        var entry = BlackFlowSpirePresentationClip.Load("zone-transition", "rl6_main_trans_enter");
        var timeline = CreateTween().SetIgnoreTimeScale();
        timeline.TweenMethod(Callable.From<float>(time => SampleEntry(entry, time)), 0f, (float)entry.Length, entry.Length);
        // The shared RL06 entry runs with the area artwork. The weather sequence
        // is appended, so it can finish even if its clip extends past the art.
        timeline.TweenCallback(Callable.From(() =>
        {
            _wipe.Hide();
            var weather = BlackFlowSpireTopiaUi.PlayZoneEntryTransition(_frame, map);
            if (weather != null) weather.Finished += () => EndEntry(waitForArtwork: true);
            else EndEntry(waitForArtwork: true);
        }));
        SampleEntry(entry, 0);
    }

    private void SampleEntry(BlackFlowSpirePresentationClip clip, float time)
    {
        _art.PivotOffset = _art.Size / 2;
        _art.Scale = Vector2.One * clip.Sample("group_bg/image_bg", "m_ScaleCurves", time);
        _art.Modulate = new Color(1, 1, 1, clip.Sample("group_content/group_basic", "m_Alpha", time));
        _wipe.Scale = Vector2.One * clip.Sample("trans_wipe", "m_ScaleCurves", time);
        _wipeMaterial.SetShaderParameter("progress", clip.Sample("trans_wipe", "m_Color.g", time));
        _veil.Color = new Color(0, 0, 0, clip.Sample("trans_black", "m_Color.a", time));
    }

    private void EndEntry(bool waitForArtwork)
    {
        if (waitForArtwork && _player.IsPlaying())
        {
            _player.AnimationFinished += _ => EndEntry(waitForArtwork: false);
            return;
        }
        BeginExit();
    }

    private void Resize()
    {
        var area = _viewport!.GetVisibleRect().Size;
        var scale = Math.Min(area.X / _frame.Size.X, area.Y / _frame.Size.Y);
        _frame.Scale = Vector2.One * scale;
        _frame.Position = (area - _frame.Size * scale) / 2;
    }

    public override void _Input(InputEvent input) => GetViewport().SetInputAsHandled();

    private void BeginExit()
    {
        if (_closing) return;
        _closing = true;
        var clip = BlackFlowSpirePresentationClip.Load("zone-transition", "rl6_main_trans_exit");
        var exit = CreateTween().SetIgnoreTimeScale();
        exit.TweenMethod(Callable.From<float>(time =>
        {
            _veil.Color = new Color(0, 0, 0, clip.Sample("trans_black", "m_Color.a", time));
            var show = clip.Sample("group_bg", "m_IsActive", time) > 0.5f;
            _backdrop.Visible = _frame.Visible = show;
        }), 0f, (float)clip.Length, clip.Length);
        exit.TweenCallback(Callable.From(QueueFree));
    }

    public override void _ExitTree()
    {
        if (_viewport != null) _viewport.SizeChanged -= Resize;
    }
}
