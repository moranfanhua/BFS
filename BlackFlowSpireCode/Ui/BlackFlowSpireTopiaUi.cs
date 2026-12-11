using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Audio;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Topia;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui;

internal static class BlackFlowSpireTopiaUi
{
    private const string IconDirectory = "res://BlackFlowSpire/Images/Map/Topia/Icons/";
    private const string AreaTileDirectory = "res://BlackFlowSpire/Images/Map/Topia/AreaTiles/";
    private const string FxDirectory = "res://BlackFlowSpire/Images/Map/Topia/Fx/";
    private const string DisturbShaderPath = "res://BlackFlowSpire/Shaders/Map/BlackFlowSpire_topia_disturb.gdshader";
    private const string EyeScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireTopiaEye.tscn";
    private const string HudScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireTopiaHud.tscn";
    private const string ClearTipScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireTopiaClearTip.tscn";
    private const string NodeOverlayScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireNodeTopiaOverlay.tscn";
    private const string TransitionScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireTopiaTransition.tscn";

    private static readonly Color GoodAreaTint = new(0.45f, 0.88f, 0.78f, 0.46f);
    private static readonly Color BadAreaTint = new(0.52f, 0.09f, 0.13f, 0.56f);

    public static Texture2D? LoadIcon(string? iconId)
    {
        if (string.IsNullOrWhiteSpace(iconId)) return null;
        var path = $"{IconDirectory}{iconId}.png";
        return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
    }

    public static void RenderAreaLayer(Control world, BlackFlowSpireMap map, Vector2 spacing)
    {
        var tiles = BlackFlowSpireTopiaRules.ComputeAreaTiles(map);
        if (tiles.Count == 0 || map.Topia is not { Cleared: false } topia
            || BlackFlowSpireTopiaCatalog.FindPractopia(topia.PractopiaId) is not { } main)
            return;

        var layer = new Control
        {
            Name = "WeatherAreaLayer",
            Size = world.Size,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        world.AddChild(layer);
        var tint = main.IsPositive ? GoodAreaTint : BadAreaTint;
        foreach (var tile in tiles)
        {
            var path = $"{AreaTileDirectory}area_tile_{tile.Mask}.png";
            if (!ResourceLoader.Exists(path)) continue;
            var texture = ResourceLoader.Load<Texture2D>(path);
            var centerX = 80f + (tile.GridX - 0.5f) * spacing.X;
            var centerY = 80f + (map.Options.Height - 0.5f - tile.GridY) * spacing.Y;
            var rect = new TextureRect
            {
                Texture = texture,
                Position = new Vector2(centerX - spacing.X / 2f, centerY - spacing.Y / 2f),
                Size = spacing,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                Modulate = tint,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            layer.AddChild(rect);
        }
    }

    public static void AttachNodeMarker(Control visual, Control glyph, BlackFlowSpireMap map, int nodeId)
    {
        var kind = BlackFlowSpireTopiaRules.GetNodeTopiaKind(map, nodeId);
        if (kind == BlackFlowSpireTopiaPositiveKind.None) return;

        // Apply native good/bad_weather_disturb shader to affected map node glyphs.
        if (ResourceLoader.Exists(DisturbShaderPath))
        {
            var shader = ResourceLoader.Load<Shader>(DisturbShaderPath);
            var texName = kind == BlackFlowSpireTopiaPositiveKind.Good ? "good_weather_disturb.png" : "bad_weather_disturb.png";
            var mat = new ShaderMaterial { Shader = shader };
            if (ResourceLoader.Exists(FxDirectory + texName))
                mat.SetShaderParameter("disturb_texture", ResourceLoader.Load<Texture2D>(FxDirectory + texName));
            mat.SetShaderParameter("tint", kind == BlackFlowSpireTopiaPositiveKind.Good
                ? new Color(0.45f, 0.96f, 0.85f, 0.28f)
                : new Color(0.95f, 0.26f, 0.34f, 0.30f));
            foreach (var child in glyph.GetChildren().OfType<TextureRect>())
                child.Material = mat;
        }

        if (!BlackFlowSpireTopiaRules.IsTopiaEye(map, nodeId)) return;
        var eye = ResourceLoader.Load<PackedScene>(EyeScenePath).Instantiate<Control>();
        eye.Position = visual.Size / 2f - eye.Size / 2f;
        visual.AddChild(eye);
        visual.MoveChild(eye, 0);
    }

    public static Control CreateHudWindow(Control parent)
    {
        var hud = ResourceLoader.Load<PackedScene>(HudScenePath).Instantiate<Control>();
        parent.AddChild(hud);
        return hud;
    }

    public static bool BindTopBarAndWindow(Control topiaIconSlot, Button topiaHotspot, Control hudWindow, BlackFlowSpireMap? map)
    {
        var main = map?.Topia is { Cleared: false } w ? BlackFlowSpireTopiaCatalog.FindPractopia(w.PractopiaId) : null;
        var sub = main != null ? BlackFlowSpireTopiaCatalog.FindSubPractopia(map!.Topia?.SubPractopiaId) : null;
        var utopia = map != null && map.Utopias.Count > 0 ? BlackFlowSpireTopiaCatalog.FindUtopia(map.Utopias[0]) : null;
        var active = main != null || utopia != null;
        topiaIconSlot.Visible = active;
        topiaHotspot.Visible = active;

        var data = new Godot.Collections.Dictionary
        {
            ["has_practopia"] = main != null,
            ["has_utopia"] = utopia != null,
            ["tab_practopia"] = BlackFlowSpireText.Get("TOPIA.UI.tab_practopia"),
            ["tab_utopia"] = BlackFlowSpireText.Get("TOPIA.UI.tab_utopia"),
        };

        var topIcon = topiaIconSlot.GetNode<Control>("WeatherIconItem");
        if (main != null)
        {
            var title = FormatPractopiaTitle(main, sub);
            var effect = FormatPractopiaEffect(main, sub, map!.Topia!.TopiaStep);
            var mainIcon = LoadIcon(main.IconId) ?? (Variant)default;
            var subIcon = LoadIcon(sub?.IconId) ?? (Variant)default;
            topIcon.Call("bind_weather", mainIcon, subIcon, main.IsPositive, false);
            data["main_icon"] = mainIcon;
            data["sub_icon"] = subIcon;
            data["is_positive"] = main.IsPositive;
            data["weather_title"] = title;
            data["weather_level"] = BlackFlowSpireText.Get(main.LevelNameKey);
            data["weather_const"] = BlackFlowSpireText.Get("TOPIA.UI.menu_const_desc");
            data["weather_effect"] = effect;
            data["weather_desc"] = BlackFlowSpireText.Get(main.DescKey);
            data["weather_bad_hint"] = BlackFlowSpireText.Get("TOPIA.UI.menu_bad_hint");
            data["hud_title"] = title;
        }

        if (utopia != null)
        {
            var utopiaTitle = BlackFlowSpireText.Get(utopia.InnerNameKey);
            var utopiaIcon = LoadIcon(utopia.IconId) ?? (Variant)default;
            if (main == null) topIcon.Call("bind_variation", utopiaIcon);
            data["variation_icon"] = utopiaIcon;
            data["variation_title"] = utopiaTitle;
            data["variation_const"] = BlackFlowSpireText.Get("TOPIA.UI.menu_const_desc_portal");
            data["variation_effect"] = BlackFlowSpireText.Get(utopia.FunctionDescKey);
            data["variation_desc"] = BlackFlowSpireText.Get(utopia.DescKey);
            if (main == null) data["hud_title"] = utopiaTitle;
        }

        hudWindow.Call("bind_state", data);
        return active;
    }

    public static void ShowClearBannerIfPending(Control root, RunState state, BlackFlowSpireMap map,
        BlackFlowSpireExplorationProgress progress)
    {
        if (progress.PendingTopiaClear is not { } notice) return;
        progress.PendingTopiaClear = null;
        BlackFlowSpireGenerationService.MarkChanged(state, map, progress);

        var main = BlackFlowSpireTopiaCatalog.FindPractopia(notice.PractopiaId);
        var sub = BlackFlowSpireTopiaCatalog.FindSubPractopia(notice.SubPractopiaId);
        var tip = ResourceLoader.Load<PackedScene>(ClearTipScenePath).Instantiate<Control>();
        root.AddChild(tip);
        tip.Call("play_notice", LoadIcon(main?.IconId) ?? (Variant)default, LoadIcon(sub?.IconId) ?? (Variant)default,
            BlackFlowSpireText.Get("TOPIA.UI.clear_banner"));
    }

    public static Control CreateNodeDetailsOverlay(Control detailsCanvas)
    {
        var overlay = ResourceLoader.Load<PackedScene>(NodeOverlayScenePath).Instantiate<Control>();
        detailsCanvas.AddChild(overlay);
        return overlay;
    }

    public static void BindNodeDetailsOverlay(Control overlay, BlackFlowSpireMap map, int nodeId)
    {
        var kind = BlackFlowSpireTopiaRules.GetNodeTopiaKind(map, nodeId);
        if (kind == BlackFlowSpireTopiaPositiveKind.None
            || map.Topia is not { Cleared: false } topia
            || BlackFlowSpireTopiaCatalog.FindPractopia(topia.PractopiaId) is not { } main)
        {
            overlay.Call("hide_weather");
            return;
        }

        var sub = BlackFlowSpireTopiaCatalog.FindSubPractopia(topia.SubPractopiaId);
        var isEye = BlackFlowSpireTopiaRules.IsTopiaEye(map, nodeId);
        var data = new Godot.Collections.Dictionary
        {
            ["affected"] = true,
            ["is_positive"] = main.IsPositive,
            ["is_eye"] = isEye,
            ["main_icon"] = LoadIcon(main.IconId) ?? (Variant)default,
            ["sub_icon"] = LoadIcon(sub?.IconId) ?? (Variant)default,
            ["title"] = FormatPractopiaTitle(main, sub),
            ["level"] = BlackFlowSpireText.Get(main.LevelNameKey),
            ["tag"] = BlackFlowSpireText.Get("TOPIA.UI.node_const_desc"),
            ["effect"] = FormatPractopiaEffect(main, sub, topia.TopiaStep),
            ["remove_hint"] = BlackFlowSpireText.Get("TOPIA.UI.menu_remove_hint"),
            ["eye_name"] = BlackFlowSpireText.Get("TOPIA.UI.node_eye_name"),
            ["eye_hint"] = BlackFlowSpireText.Get("TOPIA.UI.node_eye_hint"),
        };
        overlay.Call("bind_node_weather", data);
    }

    // Mirrors RL06MainTransitionView.TransitionContent._LoadWeatherContent and _RenderWeatherView.
    public static Tween? PlayZoneEntryTransition(Control frame, BlackFlowSpireMap? map)
    {
        if (map == null) return null;
        var main = map.Topia is { Cleared: false } w ? BlackFlowSpireTopiaCatalog.FindPractopia(w.PractopiaId) : null;
        if (main != null)
        {
            var sub = BlackFlowSpireTopiaCatalog.FindSubPractopia(map.Topia?.SubPractopiaId);
            var transition = ResourceLoader.Load<PackedScene>(TransitionScenePath).Instantiate<Control>();
            frame.AddChild(transition);
            var desc = sub == null
                ? BlackFlowSpireText.Get("TOPIA.UI.transition_practopia", ("MainName", BlackFlowSpireText.Get(main.NameKey)))
                : BlackFlowSpireText.Get("TOPIA.UI.transition_practopia_with_sub",
                    ("MainName", BlackFlowSpireText.Get(main.NameKey)), ("SubName", BlackFlowSpireText.Get(sub.NameKey)));
            BlackFlowSpireUiSound.Play(frame, "g_ui_weather_rl6");
            return transition.Call(main.IsPositive ? "play_good" : "play_bad",
                LoadIcon(main.IconBigId) ?? (Variant)default,
                LoadIcon(sub?.IconId) ?? (Variant)default,
                desc).As<Tween>();
        }

        var utopia = map.Utopias.Count > 0 ? BlackFlowSpireTopiaCatalog.FindUtopia(map.Utopias[0]) : null;
        if (utopia != null)
        {
            var transition = ResourceLoader.Load<PackedScene>(TransitionScenePath).Instantiate<Control>();
            frame.AddChild(transition);
            BlackFlowSpireUiSound.Play(frame, "g_ui_weather_rl6");
            return transition.Call("play_treehole",
                LoadIcon(utopia.IconId) ?? (Variant)default,
                BlackFlowSpireText.Get("TOPIA.UI.transition_utopia", ("OuterName", BlackFlowSpireText.Get(utopia.OuterNameKey)))).As<Tween>();
        }
        return null;
    }

    private static string FormatPractopiaTitle(BlackFlowSpirePractopiaDefinition main, BlackFlowSpireSubPractopiaDefinition? sub)
    {
        var mainName = BlackFlowSpireText.Get(main.NameKey);
        if (sub == null) return mainName;
        var subName = BlackFlowSpireText.Get(sub.NameKey);
        return BlackFlowSpireText.Get("TOPIA.UI.full_name_format", ("MainName", mainName), ("SubName", subName));
    }

    private static string FormatPractopiaEffect(BlackFlowSpirePractopiaDefinition main, BlackFlowSpireSubPractopiaDefinition? sub,
        int stepCount)
    {
        var mainEffect = BlackFlowSpireText.Get(main.FunctionDescKey);
        if (sub == null) return mainEffect;
        var subName = BlackFlowSpireText.Get(sub.NameKey);
        var subEffect = BlackFlowSpireText.Get(sub.FunctionDescKey);
        return BlackFlowSpireText.Get("TOPIA.UI.multi_effect_format",
            ("MainEffect", mainEffect), ("SubName", subName), ("SubEffect", subEffect));
    }
}
