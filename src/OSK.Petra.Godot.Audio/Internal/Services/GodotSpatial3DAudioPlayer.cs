using Godot;
using System;
using OSK.Petra.Audio.Events;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Godot.Audio.Internal.Services;

internal class GodotSpatial3DAudioPlayer : GodotAudioPlayer, IAudioPlayer
{
    #region Variables

    private AudioStreamPlayer3D _audio3DPlayer;
    private bool _isMuted;
    private float _volume;
    private float _audioPosition;

    #endregion

    #region Constructors

    public GodotSpatial3DAudioPlayer(AudioStreamPlayer3D audio3D, AudioPersistence playBehavior)
    {
        ArgumentNullException.ThrowIfNull(audio3D);

        _audio3DPlayer = audio3D;
        switch (playBehavior)
        {
            case AudioPersistence.OneShot:
                _audio3DPlayer.Finished += Dispose;
                break;
            case AudioPersistence.Loop:
                _audio3DPlayer.Finished += () =>
                {
                    Reset();
                    Start();
                };
                break;
        }
    }

    #endregion

    #region IAudioPlayer

    public event Action<AudioPlayerEvent> OnAudioPlayerEvent;

    public bool IsPlaying => _audio3DPlayer.Playing;

    public void Dispose()
    {
        _audio3DPlayer.QueueFree();
        IsDisposed = true;
        OnAudioPlayerEvent?.Invoke(new AudioPlayerEndedEvent(this));
    }

    public void Reset()
    {
        _audioPosition = 0;
    }

    public void SetMute(bool mute)
    {
        _audio3DPlayer.VolumeLinear = mute
            ? 0
            : _volume;


        if (_isMuted != mute)
        {
            _isMuted = mute;
            OnAudioPlayerEvent?.Invoke(new AudioPlayerMuteToggleEvent(this, mute));
        }
    }

    public void SetVolume(float volume)
    {
        if (_volume == volume)
        {
            return;
        }
        if (volume > 1)
        {
            volume /= 100;
        }
        _volume = Math.Clamp(volume, 0, 1);

        if (_isMuted)
        {
            return;
        }

        _audio3DPlayer.VolumeLinear = volume;
        OnAudioPlayerEvent?.Invoke(new AudioPlayerVolumeChangedEvent(this));
    }

    public void Start()
    {
        _audio3DPlayer.Play(_audioPosition);

        OnAudioPlayerEvent?.Invoke(new AudioPlayerStartEvent(this));
    }

    public void Stop()
    {
        _audio3DPlayer.Stop();
        _audioPosition = _audio3DPlayer.GetPlaybackPosition();

        OnAudioPlayerEvent?.Invoke(new AudioPlayerStopEvent(this));
    }

    #endregion
}
