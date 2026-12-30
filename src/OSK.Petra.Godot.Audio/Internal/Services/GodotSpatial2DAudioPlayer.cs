using Godot;
using System;
using OSK.Petra.Audio.Events;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Godot.Audio.Internal.Services;

internal class GodotSpatial2DAudioPlayer : GodotAudioPlayer, IAudioPlayer
{
    #region Variables

    private AudioStreamPlayer2D _audio2DPlayer;
    private bool _isMuted;
    private float _volume;
    private float _audioPosition;

    #endregion

    #region Constructors

    public GodotSpatial2DAudioPlayer(AudioStreamPlayer2D audio2D, AudioPersistence playBehavior)
    {
        ArgumentNullException.ThrowIfNull(audio2D);

        _audio2DPlayer = audio2D;
        switch (playBehavior)
        {
            case AudioPersistence.OneShot:
                _audio2DPlayer.Finished += Dispose;
                break;
            case AudioPersistence.Loop:
                _audio2DPlayer.Finished += () =>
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

    public bool IsPlaying => _audio2DPlayer.Playing;

    public void Dispose()
    {
        _audio2DPlayer.QueueFree();
        IsDisposed = true;
        OnAudioPlayerEvent?.Invoke(new AudioPlayerEndedEvent(this));
    }

    public void Reset()
    {
        _audioPosition = 0;
    }

    public void SetMute(bool mute)
    {
        _audio2DPlayer.VolumeLinear = mute
            ? 0
            : _volume;

        if (mute != _isMuted)
        {
            _isMuted = mute;
            OnAudioPlayerEvent?.Invoke(new AudioPlayerMuteToggleEvent(this, mute));
        }
    }

    public void SetVolume(float volume)
    {
        if (volume == _volume)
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

        _audio2DPlayer.VolumeLinear = volume;
        OnAudioPlayerEvent?.Invoke(new AudioPlayerVolumeChangedEvent(this));
    }

    public void Start()
    {
        _audio2DPlayer.Play(_audioPosition);
        OnAudioPlayerEvent?.Invoke(new AudioPlayerStartEvent(this));
    }

    public void Stop()
    {
        _audio2DPlayer.Stop();
        _audioPosition = _audio2DPlayer.GetPlaybackPosition();
        OnAudioPlayerEvent?.Invoke(new AudioPlayerStopEvent(this));
    }

    #endregion
}
