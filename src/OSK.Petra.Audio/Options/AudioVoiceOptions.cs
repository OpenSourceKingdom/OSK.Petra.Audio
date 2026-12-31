using OSK.Petra.Audio.Models;
using System;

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
    /// The volume of the voice from 0 to 1. Values outside of that are clamped.
    /// </summary>
    public float Volume { get; init; } = 1;

    /// <summary>
    /// How far into the audio the voice starts the first time. Later, use <see cref="IAudioVoice.PlaybackTime"/>.
    /// </summary>
    public TimeSpan PlaybackTime { get; init; }

    #endregion
}