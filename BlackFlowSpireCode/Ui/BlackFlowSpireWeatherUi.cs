using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Map.Weather;
using BlackFlowSpire.Persistence;
using Godot;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui;

internal static class BlackFlowSpireWeatherUi
{
    private const string IconDirectory = "res://BlackFlowSpire/Images/Map/Weather/Icons/";
    private const string AreaTileDirectory = "res://BlackFlowSpire/Images/Map/Weather/AreaTiles/";
    private const string FxDirectory = "res://BlackFlowSpire/Images/Map/Weather/Fx/";
    private const string DisturbShaderPath = "res://BlackFlowSpire/Shaders/Map/BlackFlowSpire_weather_disturb.gdshader";
    private const string EyeScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireWeatherEye.tscn";
    private const string HudScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireWeatherHud.tscn";
    private const string ClearTipScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireWeatherClearTip.tscn";
    private const string NodeOverlayScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireNodeWeatherOverlay.tscn";
    private const string TransitionScenePath = "res://BlackFlowSpire/Scenes/Map/BlackFlowSpireWeatherTransition.tscn";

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
        var tiles = BlackFlowSpireWeatherRules.ComputeAreaTiles(map);
        if (tiles.Count == 0 || map.Weather is not { Cleared: false } weather
            || BlackFlowSpireWeatherCatalog.FindMain(weather.MainWeatherId) is not { } main)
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
        var kind = BlackFlowSpireWeatherRules.GetNodeWeatherKind(map, nodeId);
        if (kind == BlackFlowSpireWeatherPositiveKind.None) return;

        // Apply native good/bad_weather_disturb shader to affected map node glyphs.
        if (ResourceLoader.Exists(DisturbShaderPath))
        {
            var shader = ResourceLoader.Load<Shader>(DisturbShaderPath);
            var texName = kind == BlackFlowSpireWeatherPositiveKind.Good ? "good_weather_disturb.png" : "bad_weather_disturb.png";
            var mat = new ShaderMaterial { Shader = shader };
            if (ResourceLoader.Exists(FxDirectory + texName))
                mat.SetShaderParameter("disturb_texture", ResourceLoader.Load<Texture2D>(FxDirectory + texName));
            mat.SetShaderParameter("tint", kind == BlackFlowSpireWeatherPositiveKind.Good
                ? new Color(0.45f, 0.96f, 0.85f, 0.28f)
                : new Color(0.95f, 0.26f, 0.34f, 0.30f));
            foreach (var child in glyph.GetChildren().OfType<TextureRect>())
                child.Material = mat;
        }

        if (!BlackFlowSpireWeatherRules.IsWeatherEye(map, nodeId)) return;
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

    public static bool BindTopBarAndWindow(Control weatherIconSlot, Button weatherHotspot, Control hudWindow, BlackFlowSpireMap? map)
    {
        var main = map?.Weather is { Cleared: false } w ? BlackFlowSpireWeatherCatalog.FindMain(w.MainWeatherId) : null;
        var sub = main != null ? BlackFlowSpireWeatherCatalog.FindSub(map!.Weather?.SubWeatherId) : null;
        var variation = map != null && map.Variations.Count > 0 ? BlackFlowSpireWeatherCatalog.FindVariation(map.Variations[0]) : null;
        var active = main != null || variation != null;
        weatherIconSlot.Visible = active;
        weatherHotspot.Visible = active;

        var data = new Godot.Collections.Dictionary
        {
            ["has_practopia"] = main != null,
            ["has_utopia"] = variation != null,
            ["tab_practopia"] = BlackFlowSpireText.Get("WEATHER.UI.tab_practopia"),
            ["tab_utopia"] = BlackFlowSpireText.Get("WEATHER.UI.tab_utopia"),
        };

        var topIcon = weatherIconSlot.GetNode<Control>("WeatherIconItem");
        if (main != null)
        {
            var title = FormatWeatherTitle(main, sub);
            var effect = FormatWeatherEffect(main, sub, map!.Weather!.WeatherStep);
            var mainIcon = LoadIcon(main.IconId) ?? (Variant)default;
            var subIcon = LoadIcon(sub?.IconId) ?? (Variant)default;
            topIcon.Call("bind_weather", mainIcon, subIcon, main.IsPositive, false);
            data["main_icon"] = mainIcon;
            data["sub_icon"] = subIcon;
            data["is_positive"] = main.IsPositive;
            data["weather_title"] = title;
            data["weather_level"] = BlackFlowSpireText.Get(main.LevelNameKey);
            data["weather_const"] = BlackFlowSpireText.Get("WEATHER.UI.menu_const_desc");
            data["weather_effect"] = effect;
            data["weather_desc"] = BlackFlowSpireText.Get(main.DescKey);
            data["weather_bad_hint"] = BlackFlowSpireText.Get("WEATHER.UI.menu_bad_hint");
            data["hud_title"] = title;
        }

        if (variation != null)
        {
            var vTitle = BlackFlowSpireText.Get(variation.InnerNameKey);
            var vIcon = LoadIcon(variation.IconId) ?? (Variant)default;
            if (main == null) topIcon.Call("bind_variation", vIcon);
            data["variation_icon"] = vIcon;
            data["variation_title"] = vTitle;
            data["variation_const"] = BlackFlowSpireText.Get("WEATHER.UI.menu_const_desc_portal");
            data["variation_effect"] = BlackFlowSpireText.Get(variation.FunctionDescKey);
            data["variation_desc"] = BlackFlowSpireText.Get(variation.DescKey);
            if (main == null) data["hud_title"] = vTitle;
        }

        hudWindow.Call("bind_state", data);
        return active;
    }

    public static void ShowClearBannerIfPending(Control root, RunState state, BlackFlowSpireMap map,
        BlackFlowSpireExplorationProgress progress)
    {
        if (progress.PendingWeatherClear is not { } notice) return;
        progress.PendingWeatherClear = null;
        BlackFlowSpireGenerationService.MarkChanged(state, map, progress);

        var main = BlackFlowSpireWeatherCatalog.FindMain(notice.MainWeatherId);
        var sub = BlackFlowSpireWeatherCatalog.FindSub(notice.SubWeatherId);
        var tip = ResourceLoader.Load<PackedScene>(ClearTipScenePath).Instantiate<Control>();
        root.AddChild(tip);
        tip.Call("play_notice", LoadIcon(main?.IconId) ?? (Variant)default, LoadIcon(sub?.IconId) ?? (Variant)default,
            BlackFlowSpireText.Get("WEATHER.UI.clear_banner"));
    }

    public static Control CreateNodeDetailsOverlay(Control detailsCanvas)
    {
        var overlay = ResourceLoader.Load<PackedScene>(NodeOverlayScenePath).Instantiate<Control>();
        detailsCanvas.AddChild(overlay);
        return overlay;
    }

    public static void BindNodeDetailsOverlay(Control overlay, BlackFlowSpireMap map, int nodeId)
    {
        var kind = BlackFlowSpireWeatherRules.GetNodeWeatherKind(map, nodeId);
        if (kind == BlackFlowSpireWeatherPositiveKind.None
            || map.Weather is not { Cleared: false } weather
            || BlackFlowSpireWeatherCatalog.FindMain(weather.MainWeatherId) is not { } main)
        {
            overlay.Call("hide_weather");
            return;
        }

        var sub = BlackFlowSpireWeatherCatalog.FindSub(weather.SubWeatherId);
        var isEye = BlackFlowSpireWeatherRules.IsWeatherEye(map, nodeId);
        var data = new Godot.Collections.Dictionary
        {
            ["affected"] = true,
            ["is_positive"] = main.IsPositive,
            ["is_eye"] = isEye,
            ["main_icon"] = LoadIcon(main.IconId) ?? (Variant)default,
            ["sub_icon"] = LoadIcon(sub?.IconId) ?? (Variant)default,
            ["title"] = FormatWeatherTitle(main, sub),
            ["level"] = BlackFlowSpireText.Get(main.LevelNameKey),
            ["tag"] = BlackFlowSpireText.Get("WEATHER.UI.node_const_desc"),
            ["effect"] = FormatWeatherEffect(main, sub, weather.WeatherStep),
            ["remove_hint"] = BlackFlowSpireText.Get("WEATHER.UI.menu_remove_hint"),
            ["eye_name"] = BlackFlowSpireText.Get("WEATHER.UI.node_eye_name"),
            ["eye_hint"] = BlackFlowSpireText.Get("WEATHER.UI.node_eye_hint"),
        };
        overlay.Call("bind_node_weather", data);
    }

    // Mirrors RL06MainTransitionView.TransitionContent._LoadWeatherContent and _RenderWeatherView.
    public static void AttachZoneEntryTransition(Control frame, BlackFlowSpireMap? map)
    {
        if (map == null) return;
        var main = map.Weather is { Cleared: false } w ? BlackFlowSpireWeatherCatalog.FindMain(w.MainWeatherId) : null;
        if (main != null)
        {
            var sub = BlackFlowSpireWeatherCatalog.FindSub(map.Weather?.SubWeatherId);
            var transition = ResourceLoader.Load<PackedScene>(TransitionScenePath).Instantiate<Control>();
            frame.AddChild(transition);
            var desc = sub == null
                ? BlackFlowSpireText.Get("WEATHER.UI.transition_practopia", ("MainName", BlackFlowSpireText.Get(main.NameKey)))
                : BlackFlowSpireText.Get("WEATHER.UI.transition_practopia_with_sub",
                    ("MainName", BlackFlowSpireText.Get(main.NameKey)), ("SubName", BlackFlowSpireText.Get(sub.NameKey)));
            transition.Call(main.IsPositive ? "play_good" : "play_bad",
                LoadIcon(main.IconBigId) ?? (Variant)default,
                LoadIcon(sub?.IconId) ?? (Variant)default,
                desc);
            return;
        }

        var variation = map.Variations.Count > 0 ? BlackFlowSpireWeatherCatalog.FindVariation(map.Variations[0]) : null;
        if (variation != null)
        {
            var transition = ResourceLoader.Load<PackedScene>(TransitionScenePath).Instantiate<Control>();
            frame.AddChild(transition);
            transition.Call("play_treehole",
                LoadIcon(variation.IconId) ?? (Variant)default,
                BlackFlowSpireText.Get("WEATHER.UI.transition_utopia", ("OuterName", BlackFlowSpireText.Get(variation.OuterNameKey))));
        }
    }

    private static string FormatWeatherTitle(BlackFlowSpireMainWeatherDefinition main, BlackFlowSpireSubWeatherDefinition? sub)
    {
        var mainName = BlackFlowSpireText.Get(main.NameKey);
        if (sub == null) return mainName;
        var subName = BlackFlowSpireText.Get(sub.NameKey);
        return BlackFlowSpireText.Get("WEATHER.UI.full_name_format", ("MainName", mainName), ("SubName", subName));
    }

    private static string FormatWeatherEffect(BlackFlowSpireMainWeatherDefinition main, BlackFlowSpireSubWeatherDefinition? sub,
        int stepCount)
    {
        var mainEffect = BlackFlowSpireText.Get(main.FunctionDescKey);
        if (sub == null) return mainEffect;
        var subName = BlackFlowSpireText.Get(sub.NameKey);
        var subEffect = BlackFlowSpireText.Get(sub.FunctionDescKey);
        return BlackFlowSpireText.Get("WEATHER.UI.multi_effect_format",
            ("MainEffect", mainEffect), ("SubName", subName), ("SubEffect", subEffect));
    }
}
