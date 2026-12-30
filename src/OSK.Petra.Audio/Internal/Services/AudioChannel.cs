using System;
using OSK.Petra.Audio.Events;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Internal.Services;

internal abstract class AudioChannel(Guid id) : IAudioChannel
{
    #region Variables

    protected IAudioChannel ParentChannel;
    private float _volume;
    private bool _muted;

    #endregion

    #region Api

    public void SetParentChannel(IAudioChannel parentChannel)
    {
        ParentChannel = parentChannel;
    }

    public void RecalculateVolume()
        => Volume = _volume;

    #endregion

    #region IAudioChannel

    public event Action<AudioChannelEvent> OnChannelEvent;

    public Guid Id => id;

    public float Volume
    {
        get => _volume;
        set
        {
            _volume = value;
            EffectiveVolume = (ParentChannel?.EffectiveVolume ?? 1) * Volume;
            ApplyEffectiveVolume();
        }
    }

    public float EffectiveVolume { get; private set; }

    public bool IsMuted
    {
        get => _muted;
        set
        {
            _muted = value;
            ApplyChannelMute();
        }
    }
    public abstract bool IsPlaying { get; }

    public abstract void Play();
    public abstract void Stop();
    public abstract void Reset();
    public abstract void Dispose();

    #endregion

    #region Helpers

    protected abstract void ApplyChannelMute();

    protected abstract void ApplyEffectiveVolume();

    protected void PublishChannelEvent(AudioChannelEvent channelEvent)
        => OnChannelEvent?.Invoke(channelEvent);

    #endregion
}
