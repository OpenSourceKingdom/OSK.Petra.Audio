using OSK.Hexagonal.MetaData;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using System;

namespace OSK.Petra.Audio.Ports;

/// <summary>
/// Plays the audio of one voice with a game engine. Games use <see cref="IAudioVoice"/> instead.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Its volume, pause and playback time can be set before it plays, and must be kept until then.</item>
/// <item>Disposing it stops the audio and releases what the engine used for it. It's disposed once, and not used after that.</item>
/// </list>
/// </remarks>
[HexagonalIntegration(HexagonalIntegrationType.IntegrationRequired)]
public interface IAudioPlayer : IDisposable
{
    /// <summary>
    /// Whether the audio is still playing. It becomes false when the audio reaches its end.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>It isn't checked while the player is paused.</item>
    /// <item>If looping audio ends, the audio system plays it again. An engine only has to loop by itself to avoid a gap.</item>
    /// </list>
    /// </remarks>
    bool IsPlaying { get; }

    /// <summary>
    /// How far into the audio the player is. It can also be set while paused, and then stays paused.
    /// </summary>
    TimeSpan PlaybackTime { get; set; }

    /// <summary>
    /// Starts the audio from <see cref="PlaybackTime"/>, or from its beginning if it has already reached its end. If it's paused, it
    /// waits until it's resumed.
    /// </summary>
    /// <returns>An error if it can't be played.</returns>
    Output Play();

    /// <summary>
    /// Sets the volume of this player only, without the volume of its group.
    /// </summary>
    /// <param name="volume">The volume from 0 to 1.</param>
    void SetVolume(float volume);

    /// <summary>
    /// Pauses the audio, or continues it from where it was paused.
    /// </summary>
    /// <param name="isPaused">Whether the audio is paused.</param>
    void SetPaused(bool isPaused);
}