using System;
using System.Threading;
using OSK.Petra.Audio.Events;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Internal.Services;

internal class AudioSource : AudioChannel, IAudioSource
{
    #region Variables

    private IAudioPlayer _audioPlayer;
    private readonly AudioDetails _details;

    private bool IsDisposed() => _audioPlayer is null;
    
    #endregion

    #region Constructors

    public AudioSource(Guid id, IAudioPlayer audioPlayer, AudioDetails details)
        : this(id, audioPlayer, details, CancellationToken.None)
    {
    }

    public AudioSource(Guid id, IAudioPlayer audioPlayer, AudioDetails details, CancellationToken cancellationToken)
        : base(id)
    {
        if (audioPlayer is null)
        {
            throw new ArgumentNullException(nameof(audioPlayer));
        }
        if (details is null)
        {
            throw new ArgumentNullException(nameof(details));
        }

        _audioPlayer = audioPlayer;
        _details = details;

        cancellationToken.Register(Dispose);
        _audioPlayer.OnAudioPlayerEvent += ProcessAudioPlayerEvent;
    }

    #endregion

    #region AudioChannel Overrides

    protected override void ApplyEffectiveVolume()
    {
        if (IsDisposed())
        {
            return;
        }

        _audioPlayer.SetVolume(EffectiveVolume);
    }

    protected override void ApplyChannelMute()
    {
        if (IsDisposed())
        {
            return;
        }

        _audioPlayer.SetMute(IsMuted);
    }

    #endregion

    #region IAudioSource

    public AudioDetails Details => _details;

    public override bool IsPlaying => _audioPlayer.IsPlaying;

    public override void Reset()
    {
        _audioPlayer.Reset();
    }

    public override void Play()
    {
        if (IsPlaying)
        {
            return;
        }

        _audioPlayer.Start();
    }

    public override void Stop()
    {
        if (!IsPlaying)
        {
            return;
        }

        _audioPlayer.Stop();
    }

    public override void Dispose()
    {
        if (_audioPlayer is null)
        {
            return;
        }

        _audioPlayer.OnAudioPlayerEvent -= ProcessAudioPlayerEvent;
        _audioPlayer.Dispose();
        _audioPlayer = null;

        PublishChannelEvent(new AudioChannelDisposedEvent(this));
    }

    #endregion

    #region Helpers

    private void ProcessAudioPlayerEvent(AudioPlayerEvent audioPlayerEvent)
    {
        if (audioPlayerEvent is AudioPlayerEndedEvent)
        {
            Dispose();
        }
    }

    #endregion
}
