using OSK.Petra.Audio.Models;
using System;
using System.Threading;

namespace OSK.Petra.Audio.Options;

/// <summary>
/// Chooses how a voice is created.
/// </summary>
public sealed record AudioVoiceOptions
{
    #region Api

    /// <summary>
    /// Whether the voice starts playing before it's returned.
    /// </summary>
    public bool StartImmediately { get; init; }

    /// <summary>
    /// Whether the voice is released once it ends for any reason, so that it can't be played again. If it's null, every voice is
    /// released except those of looping audio.
    /// </summary>
    public bool? ReleaseWhenEnded { get; init; }

    /// <summary>
    /// The volume of the voice from 0 to 1. Values outside of that are clamped, and one above 1 is logged as a warning.
    /// </summary>
    public float Volume { get; init; } = 1;

    /// <summary>
    /// How far into the audio the voice starts the first time. Later, use <see cref="IAudioVoice.PlaybackTime"/>.
    /// </summary>
    public TimeSpan PlaybackTime { get; init; }

    /// <summary>
    /// Stops and releases the voice as soon as it's cancelled, such as when the level that the voice belongs to is unloaded.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Share one token between all the voices of a level to stop them together.</item>
    /// <item>Cancel it from the game's main thread. <see cref="CancellationTokenSource.CancelAfter(TimeSpan)"/> cancels from another thread.</item>
    /// <item>If it's already cancelled, nothing is played. That isn't an error, and the voice is <see cref="AudioState.Stopped"/>.</item>
    /// </list>
    /// </remarks>
    public CancellationToken CancellationToken { get; init; }

    #endregion
}