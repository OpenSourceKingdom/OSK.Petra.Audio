using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Internal.Services;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OSK.Petra.Audio.Internal;

internal class AudioVoice(IAudioDefinition audio, AudioGroup group, AudioSystem system, bool releaseWhenEnded, CancellationToken cancellationToken)
    : IAudioVoice
{
    #region Variables

    // Only set from when it's prepared until the voice ends, so that a voice that's kept doesn't hold on to anything of the engine
    private IAudioPlayer? _player;

    // Only registered while there's a player, so that a token that lives long doesn't keep voices that have ended in memory
    private CancellationTokenRegistration _cancellation;

    private float _volume = 1;
    private TimeSpan _startTime;
    private bool _isActive;
    private bool _isPaused;
    private bool _isPlayerPaused;
    private AudioState _inactiveState = AudioState.Stopped;
    private AudioInformation? _information;
    private TaskCompletionSource<AudioState>? _ended;

    #endregion

    #region IAudioHandler

    public float Volume
    {
        get => _volume;
        set
        {
            // A calculated volume can be NaN, and engines don't handle it
            if (float.IsNaN(value))
            {
                system.FailAudio(Name, Out.InvalidRequest("Its volume must be a number."));
                return;
            }

            system.CheckVolume(Name, value);
            _volume = Math.Clamp(value, 0, 1);
            _player?.SetVolume(_volume);
        }
    }

    public bool IsPlaying => State is AudioState.Playing;

    public void Pause()
    {
        if (IsActive)
        {
            _isPaused = true;
            ApplyPause();
        }
    }

    public void Resume()
    {
        _isPaused = false;
        ApplyPause();
    }

    public void Reset() => PlaybackTime = TimeSpan.Zero;

    public void Stop()
    {
        End(AudioState.Stopped);
        _startTime = TimeSpan.Zero;
    }

    #endregion

    #region IAudioVoice

    // Kept, because it identifies the voice for limits and repeat delays, and an engine may have to work it out each time
    public AudioName Name { get; } = audio.Name;

    public AudioState State
    {
        get
        {
            if (!IsActive)
            {
                return _inactiveState;
            }

            return IsPausedByAnything ? AudioState.Paused : AudioState.Playing;
        }
    }

    public AudioInformation? Information => _information ??= system.GetInformation(audio);

    public TimeSpan PlaybackTime
    {
        get => _isActive ? _player!.PlaybackTime : _startTime;
        set
        {
            var time = value < TimeSpan.Zero ? TimeSpan.Zero : value;
            if (_isActive)
            {
                _player!.PlaybackTime = time;
            }
            else
            {
                _startTime = time;
            }
        }
    }

    public Output Play()
    {
        if (!IsActive)
        {
            return system.Start(this);
        }

        Resume();

        return Out.Success();
    }

    public async Task<AudioState> WaitForEndAsync(CancellationToken cancellationToken = default)
    {
        if (!IsActive)
        {
            return _inactiveState;
        }

        // Continuing asynchronously keeps the game's code from running in the middle of an update
        _ended ??= new TaskCompletionSource<AudioState>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ended = _ended.Task;

        var cancelled = new TaskCompletionSource<AudioState>(TaskCreationOptions.RunContinuationsAsynchronously);
        using (cancellationToken.Register(() => cancelled.TrySetCanceled(cancellationToken)))
        {
            return await await Task.WhenAny(ended, cancelled.Task);
        }
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        Stop();
        ReleasePlayer();
        IsReleased = true;
    }

    #endregion

    #region Api

    public IAudioDefinition Audio => audio;

    public AudioGroup Group => group;

    public int Priority => audio.Priority ?? group.Definition.Priority;

    public bool IsActive => _isActive;

    /// <summary>
    /// Whether the voice can't be played anymore.
    /// </summary>
    public bool IsReleased { get; private set; }

    public bool IsCancelled => cancellationToken.IsCancellationRequested;

    public bool HasReachedEnd => IsPlaying && _player is { IsPlaying: false };

    /// <summary>
    /// Moves the voice to where it should start, if it has a position.
    /// </summary>
    /// <returns>An error if that position isn't available anymore.</returns>
    public virtual Output UpdateSpatialPosition() => Out.Success();

    /// <summary>
    /// Creates the player if there isn't one yet, without starting it.
    /// </summary>
    /// <returns>An error if the engine can't play the audio.</returns>
    public Output PreparePlayer(IAudioEngine engine)
    {
        if (_player is not null)
        {
            return Out.Success();
        }

        var output = CreatePlayer(engine);
        if (!output.IsSuccessful)
        {
            return output;
        }

        _player = output.Data;
        _player.SetVolume(_volume);
        system.AddVoice(this);
        _cancellation = cancellationToken.Register(Cancel);

        return Out.Success();
    }

    /// <summary>
    /// Starts the voice, or waits until it's resumed if its group is paused.
    /// </summary>
    /// <returns>An error if the engine can't play it.</returns>
    public Output Start(IAudioEngine engine)
    {
        var output = PreparePlayer(engine);
        if (!output.IsSuccessful)
        {
            return output;
        }

        // A pause from before it ended doesn't count anymore
        _isPaused = false;
        _isPlayerPaused = group.IsPaused;
        if (_isPlayerPaused)
        {
            _player!.SetPaused(true);
        }

        _player!.PlaybackTime = _startTime;
        output = _player.Play();
        if (!output.IsSuccessful)
        {
            ReleasePlayer();
            return output;
        }

        _isActive = true;
        _startTime = TimeSpan.Zero;

        return output;
    }

    /// <summary>
    /// Plays the audio again from its beginning, after it reached its end.
    /// </summary>
    /// <returns>An error if the engine can't play it.</returns>
    public Output Repeat() => _player!.Play();

    /// <summary>
    /// Handles that a limit or repeat delay held the voice back. It can still be played later.
    /// </summary>
    public void Skip()
    {
        _inactiveState = AudioState.Skipped;
        ReleasePlayer();
    }

    /// <summary>
    /// Stops the voice for good, because its token was cancelled.
    /// </summary>
    public void Cancel()
    {
        Dispose();
        _inactiveState = AudioState.Stopped;
    }

    /// <summary>
    /// Pauses or resumes the player, if the voice or its group changed.
    /// </summary>
    public void ApplyPause()
    {
        if (!_isActive || _isPlayerPaused == IsPausedByAnything)
        {
            return;
        }

        _isPlayerPaused = IsPausedByAnything;
        _player!.SetPaused(_isPlayerPaused);
    }

    public void End(AudioState state)
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _inactiveState = state;
        IsReleased = releaseWhenEnded;
        var ended = _ended;
        _ended = null;

        ReleasePlayer();
        ended?.TrySetResult(state);
    }

    /// <summary>
    /// Releases what the engine uses for the voice. If the voice is played again, it gets a new player.
    /// </summary>
    public void ReleasePlayer()
    {
        if (_player is not { } player)
        {
            return;
        }

        _player = null;
        _cancellation.Dispose();
        player.Dispose();
        system.RemoveVoice(this);
    }

    #endregion

    #region Helpers

    protected IAudioPlayer? Player => _player;

    protected AudioSystem Owner => system;

    private bool IsPausedByAnything => _isPaused || group.IsPaused;

    protected virtual Output<IAudioPlayer> CreatePlayer(IAudioEngine engine) => engine.CreatePlayer(audio);

    #endregion
}
