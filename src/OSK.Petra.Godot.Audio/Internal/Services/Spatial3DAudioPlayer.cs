using Godot;
using OSK.Extensions.Petra.Godot;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Godot.Audio.Internal.Services;

internal class Spatial3DAudioPlayer(AudioStreamPlayer3D player) : GodotAudioPlayer<AudioStreamPlayer3D>(player), ISpatialAudioPlayer
{
    #region ISpatialAudioPlayer

    public void SetSpatialPosition(SpatialPosition position)
    {
        if (IsAvailable)
        {
            Player.Position = position.Value.ToGodot3();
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
