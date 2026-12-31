using Godot;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Godot.Audio.Internal.Services;

internal class Spatial2DAudioPlayer(AudioStreamPlayer2D player) : GodotAudioPlayer<AudioStreamPlayer2D>(player), ISpatialAudioPlayer
{
    #region ISpatialAudioPlayer

    public void SetSpatialPosition(SpatialPosition position)
    {
        if (IsAvailable)
        {
            Player.Position = new Vector2(position.Value.X, position.Value.Y);
        }
    }

    #endregion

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
