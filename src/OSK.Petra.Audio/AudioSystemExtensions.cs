using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;
using System.Threading;

namespace OSK.Petra.Audio;

/// <summary>
/// Shorter ways to create and play voices.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Playing is the same as creating a voice with <see cref="AudioVoiceOptions.StartImmediately"/>.</item>
/// <item>For anything more than a cancellation token, such as a volume or playback time, use <see cref="AudioVoiceOptions"/>.</item>
/// </list>
/// </remarks>
public static class AudioSystemExtensions
{
    #region CreateVoice

    /// <summary>
    /// Creates a voice that's heard everywhere, without starting it.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<IAudioVoice> CreateVoice(this IAudioSystem system, IAudioDefinition audio, CancellationToken cancellationToken)
        => system.CreateVoice(audio, new AudioVoiceOptions { CancellationToken = cancellationToken });

    /// <summary>
    /// Creates a voice at a position in the game, without starting it.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="placement">Where to play it.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoice(this IAudioSystem system, IAudioDefinition audio, AudioPlacement placement,
        CancellationToken cancellationToken)
        => system.CreateVoice(audio, placement, new AudioVoiceOptions { CancellationToken = cancellationToken });

    #endregion

    #region Play

    /// <summary>
    /// Plays audio that's heard everywhere.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<IAudioVoice> Play(this IAudioSystem system, IAudioDefinition audio, CancellationToken cancellationToken = default)
        => system.Play(audio, new AudioVoiceOptions { CancellationToken = cancellationToken });

    /// <summary>
    /// Plays audio that's heard everywhere.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<IAudioVoice> Play(this IAudioSystem system, IAudioDefinition audio, AudioVoiceOptions? options)
        => system.CreateVoice(audio, StartImmediately(options));

    /// <summary>
    /// Plays audio at a position in the game.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="placement">Where to play it.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> Play(this IAudioSystem system, IAudioDefinition audio, AudioPlacement placement,
        CancellationToken cancellationToken = default)
        => system.Play(audio, placement, new AudioVoiceOptions { CancellationToken = cancellationToken });

    /// <summary>
    /// Plays audio at a position in the game.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="placement">Where to play it.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> Play(this IAudioSystem system, IAudioDefinition audio, AudioPlacement placement,
        AudioVoiceOptions? options)
        => system.CreateVoice(audio, placement, StartImmediately(options));

    #endregion

    #region Helpers

    private static AudioVoiceOptions StartImmediately(AudioVoiceOptions? options)
        => (options ?? new AudioVoiceOptions()) with { StartImmediately = true };

    #endregion
}