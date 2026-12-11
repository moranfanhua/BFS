using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Saves;

namespace BlackFlowSpire.Audio;

internal static class BlackFlowSpireUiSound
{
    internal static AudioStreamPlayer? Play(Node owner, string sound)
    {
        if (NonInteractiveMode.IsActive || !owner.IsInsideTree()) return null;
        var stream = ResourceLoader.Load<AudioStream>($"res://BlackFlowSpire/Audio/{sound}.wav");
        if (stream == null) return null;
        var settings = SaveManager.Instance.SettingsSave;
        var player = new AudioStreamPlayer { Stream = stream, VolumeLinear = settings.VolumeMaster * settings.VolumeSfx };
        owner.AddChild(player);
        player.Finished += player.QueueFree;
        player.Play();
        return player;
    }
}
