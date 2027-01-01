using Godot;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Scripts;
using System;

namespace OSK.Petra.Godot.Audio.Internal.Services;

/// <summary>
/// The parts that Godot's three audio players have in common, because they don't share a base class.
/// </summary>
/// <typeparam name="TPlayer">The type of the player.</typeparam>
internal abstract class GodotAudioPlayer<TPlayer>(TPlayer player) : IAudioPlayer
    where TPlayer : Node
{
    #region Variables

    private bool _isStarted;
    private bool _isPaused;

    // Godot can't pause a player that hasn't really started, or move a paused one. Those wait here until they're started or resumed.
    private TimeSpan? _waitingTime;

    #endregion

    #region IAudioPlayer

    public bool IsPlaying => IsAvailable && IsPlayerPlaying;

    public TimeSpan PlaybackTime
    {
        get => _waitingTime ?? (IsAvailable ? TimeSpan.FromSeconds(PlayerPlaybackPosition) : TimeSpan.Zero);
        set
        {
            if (!IsAvailable)
            {
                return;
            }

            if (_isStarted && !_isPaused)
            {
                PlayPlayer((float)value.TotalSeconds);
                return;
            }

            StopPlayer();
            _waitingTime = value;
        }
    }

    public Output Play()
    {
        if (!IsAvailable || !player.IsInsideTree())
        {
            return Out.InvalidRequest($"The {nameof(AudioEngine)} node isn't in the scene tree.");
        }

        _isStarted = true;
        _waitingTime ??= TimeSpan.Zero;
        if (!_isPaused)
        {
            PlayWaitingTime();
        }

        return Out.Success();
    }

    public void SetVolume(float volume)
    {
        if (IsAvailable)
        {
            PlayerVolume = volume;
        }
    }

    public void SetPaused(bool isPaused)
    {
        _isPaused = isPaused;
        if (!IsAvailable || !_isStarted)
        {
            return;
        }

        if (!isPaused && _waitingTime is not null)
        {
            PlayWaitingTime();
            return;
        }

        var playbackTime = PlaybackTime;
        IsPlayerPaused = isPaused;

        // 2D and 3D players only start in the next physics frame, and ignore being paused before that
        if (isPaused && !IsPlayerPaused && IsPlayerPlaying)
        {
            StopPlayer();
            _waitingTime = playbackTime;
        }
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (IsAvailable)
        {
            StopPlayer();
            player.QueueFree();
        }
    }

    #endregion

    #region Helpers

    protected TPlayer Player => player;

    // When the game closes, Godot can remove the player before the game stops its audio
    protected bool IsAvailable => GodotObject.IsInstanceValid(player) && !player.IsQueuedForDeletion();

    protected abstract bool IsPlayerPlaying { get; }

    protected abstract bool IsPlayerPaused { get; set; }

    protected abstract float PlayerPlaybackPosition { get; }

    protected abstract float PlayerVolume { set; }

    protected abstract void PlayPlayer(float fromPosition);

    protected abstract void StopPlayer();

    private void PlayWaitingTime()
    {
        var time = _waitingTime ?? TimeSpan.Zero;
        _waitingTime = null;
        PlayPlayer((float)time.TotalSeconds);
    }

    #endregion
}
