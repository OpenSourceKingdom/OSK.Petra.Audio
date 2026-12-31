using Godot;

namespace OSK.Petra.Godot.Audio.Internal.Services;

internal class NonSpatialAudioPlayer(AudioStreamPlayer player) : GodotAudioPlayer<AudioStreamPlayer>(player)
{
    #region GodotAudioPlayer Overrides

    protected override bool IsPlayerPlaying => Player.Playing;

    protected override bool IsPlayerPaused
    {
        get => Player.StreamPaused;
        set => Player.StreamPaused = value;
    }

    protected override float PlayerPlaybackPosition => Player.GetPlaybackPosition();

    protected override float PlayerVolume
    {
        set => Player.VolumeLinear = value;
    }

    protected override void PlayPlayer(float fromPosition) => Player.Play(fromPosition);

    protected override void StopPlayer() => Player.Stop();

    #endregion
}
