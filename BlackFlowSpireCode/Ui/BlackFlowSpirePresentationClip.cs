using System.Text.Json;
using Godot;

namespace BlackFlowSpire.Ui;

// Samples the scalar channels and tangents exported from the Unity clips.
internal sealed class BlackFlowSpirePresentationClip
{
    private readonly record struct Key(double Time, float Value, float Incoming, float Outgoing);
    private static readonly Dictionary<string, JsonDocument> Sources = new();
    private static readonly Dictionary<(string Source, string Clip), BlackFlowSpirePresentationClip> Clips = new();
    private readonly Dictionary<(string Path, string Property), Key[]> _tracks;
    internal double Length { get; }

    private BlackFlowSpirePresentationClip(JsonElement clip)
    {
        Length = clip.GetProperty("last_key_time").GetDouble();
        _tracks = clip.GetProperty("tracks").EnumerateArray().ToDictionary(
            track => (track.GetProperty("path").GetString()!, track.GetProperty("attribute").GetString()!),
            track => track.GetProperty("keys").EnumerateArray().Select(key =>
                new Key(key.GetProperty("time").GetDouble(), Scalar(key.GetProperty("value")),
                    Scalar(key.GetProperty("inSlope")), Scalar(key.GetProperty("outSlope")))).ToArray());
    }

    internal static BlackFlowSpirePresentationClip Load(string source, string name)
    {
        if (Clips.TryGetValue((source, name), out var clip)) return clip;
        if (!Sources.TryGetValue(source, out var document))
        {
            document = JsonDocument.Parse(Godot.FileAccess.GetFileAsString($"res://BlackFlowSpire/Data/Presentation/{source}.json"));
            Sources.Add(source, document);
        }
        clip = new BlackFlowSpirePresentationClip(document.RootElement.GetProperty(name));
        Clips.Add((source, name), clip);
        return clip;
    }

    private static float Scalar(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object) value = value.GetProperty("x");
        return value.ValueKind == JsonValueKind.Number ? value.GetSingle() : float.PositiveInfinity;
    }

    internal float Sample(string path, string property, double time)
    {
        var keys = _tracks[(path, property)];
        if (time <= keys[0].Time) return keys[0].Value;
        if (time >= keys[^1].Time) return keys[^1].Value;
        for (var index = 1; index < keys.Length; index++)
        {
            var right = keys[index];
            if (time > right.Time) continue;
            if (time == right.Time) return right.Value;
            var left = keys[index - 1];
            if (property == "m_IsActive" || float.IsInfinity(left.Outgoing) || float.IsInfinity(right.Incoming))
                return left.Value;
            var span = (float)(right.Time - left.Time);
            var t = (float)((time - left.Time) / span);
            var t2 = t * t;
            var t3 = t2 * t;
            return (2 * t3 - 3 * t2 + 1) * left.Value + (t3 - 2 * t2 + t) * span * left.Outgoing
                + (-2 * t3 + 3 * t2) * right.Value + (t3 - t2) * span * right.Incoming;
        }
        return keys[^1].Value;
    }

    internal Tween Play(Node owner, Action<float> sample, bool reverse = false, bool ignoreTimeScale = false)
    {
        var end = (float)Length;
        sample(reverse ? end : 0);
        var tween = owner.CreateTween().SetIgnoreTimeScale(ignoreTimeScale);
        tween.TweenMethod(Callable.From(sample), reverse ? end : 0, reverse ? 0 : end, Length);
        return tween;
    }
}
