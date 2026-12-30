using System;
using OSK.Petra.Audio.Events;

namespace OSK.Petra.Audio.Models;

public interface IAudioPlayer : IDisposable
{
    event Action<AudioPlayerEvent> OnAudioPlayerEvent;

    bool IsPlaying { get; }

    void Start();

    void Stop();

    void Reset();

    void SetMute(bool mute);

    void SetVolume(float volume);
}
