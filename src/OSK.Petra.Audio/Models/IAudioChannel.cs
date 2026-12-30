using System;
using OSK.Petra.Audio.Events;

namespace OSK.Petra.Audio.Models;

public interface IAudioChannel: IDisposable
{
    event Action<AudioChannelEvent> OnChannelEvent;

    Guid Id { get; }

    float Volume { get; set; }
    float EffectiveVolume { get; }
    bool IsMuted { get; set; }
    bool IsPlaying { get; }

    void Play();

    void Stop();

    void Reset();
}
