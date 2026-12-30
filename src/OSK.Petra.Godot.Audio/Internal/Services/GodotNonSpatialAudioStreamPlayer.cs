using Godot;
using System;
using OSK.Petra.Audio.Events;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Godot.Audio.Internal.Services;

internal class GodotNonSpatialAudioStreamPlayer : GodotAudioPlayer, IAudioPlayer
{
    #region Variables

    private AudioStreamPlayer _audioPlayer;
    private float _volume;
    private float _audioPosition;
    private bool _isMuted;

    #endregion

    #region Constructors

    public GodotNonSpatialAudioStreamPlayer(AudioStreamPlayer audioStreamPlayer, AudioPersistence playBehavior)
    {
        ArgumentNullException.ThrowIfNull(audioStreamPlayer);

        _audioPlayer = audioStreamPlayer;

        switch (playBehavior)
        {
            case AudioPersistence.OneShot:
                _audioPlayer.Finished += Dispose;
                break;
            case AudioPersistence.Loop:
                _audioPlayer.Finished += () =>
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

    public bool IsPlaying => _audioPlayer.Playing;

    public void Dispose()
    {
        _audioPlayer.QueueFree();
        IsDisposed = true;
        OnAudioPlayerEvent?.Invoke(new AudioPlayerEndedEvent(this));
    }

    public void Reset()
    {
        _audioPosition = 0;
    }

    public void SetMute(bool mute)
    {
        _audioPlayer.VolumeLinear = mute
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

        _audioPlayer.VolumeLinear = volume;
        OnAudioPlayerEvent?.Invoke(new AudioPlayerVolumeChangedEvent(this));
    }

    public void Start()
    {
        _audioPlayer.Play(_audioPosition);
        OnAudioPlayerEvent?.Invoke(new AudioPlayerStartEvent(this));
    }

    public void Stop()
    {
        _audioPlayer.Stop();
        _audioPosition = _audioPlayer.GetPlaybackPosition();
        OnAudioPlayerEvent?.Invoke(new AudioPlayerStopEvent(this));
    }

    #endregion
}
