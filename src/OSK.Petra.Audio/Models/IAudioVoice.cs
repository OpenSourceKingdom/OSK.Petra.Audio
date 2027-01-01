using OSK.Petra.Audio.Options;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// Audio that the game can start, stop and control.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>It's always safe to use, including after it has ended. It never controls another voice.</item>
/// <item>Once it ends it's released, and playing it again returns an error. Voices of looping audio, and those with <see cref="AudioVoiceOptions.ReleaseWhenEnded"/> turned off, can be played again and keep their volume.</item>
/// <item>Disposing it stops and releases it. That's only needed for a voice that was created but never played, because the engine already prepared it.</item>
/// <item>Limits and repeat delays apply each time it starts. If they hold it back, that isn't an error, its state is <see cref="AudioState.Skipped"/>, and it can be tried again.</item>
/// <item>If its group is paused, it waits until the group is resumed.</item>
/// <item>Its volume is multiplied by the volume of its group and of Master.</item>
/// <item>Pausing it is separate from pausing its group. It only plays while neither is paused.</item>
/// </list>
/// </remarks>
public interface IAudioVoice : IAudioHandler, IDisposable
{
    /// <summary>
    /// The name of the audio.
    /// </summary>
    AudioName Name { get; }

    /// <summary>
    /// What the voice is doing, or how it ended.
    /// </summary>
    AudioState State { get; }

    /// <summary>
    /// Describes the audio, such as where it comes from and its length, or null if it isn't available.
    /// </summary>
    AudioInformation? Information { get; }

    /// <summary>
    /// How far into the audio the voice is.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Set it to jump to another moment, such as 5 seconds in. Negative values become 0.</item>
    /// <item>If the voice isn't active, this is where it starts the next time it's played.</item>
    /// </list>
    /// </remarks>
    TimeSpan PlaybackTime { get; set; }

    /// <summary>
    /// Waits until the voice ends for any reason. If it isn't active, it returns immediately.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Looping audio only ends when something stops it.</item>
    /// </list>
    /// </remarks>
    /// <param name="cancellationToken">Cancels waiting. The voice keeps playing.</param>
    /// <returns>How the voice ended.</returns>
    Task<AudioState> WaitForEndAsync(CancellationToken cancellationToken = default);
}
