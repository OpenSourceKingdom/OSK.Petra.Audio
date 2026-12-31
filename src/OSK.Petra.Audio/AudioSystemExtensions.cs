using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Audio;

/// <summary>
/// Creates voices and starts them in one call.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>These are the same as creating a voice with <see cref="AudioVoiceOptions.StartImmediately"/>.</item>
/// </list>
/// </remarks>
public static class AudioSystemExtensions
{
    #region Play

    /// <summary>
    /// Plays audio that's heard everywhere.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<IAudioVoice> Play(this IAudioSystem system, IAudioDefinition audio, AudioVoiceOptions? options = null)
        => system.CreateVoice(audio, StartImmediately(options));

    /// <summary>
    /// Plays audio at a position in the game.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="placement">Where to play it.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> Play(this IAudioSystem system, IAudioDefinition audio, AudioPlacement placement,
        AudioVoiceOptions? options = null)
        => system.CreateVoice(audio, placement, StartImmediately(options));

    #endregion

    #region Helpers

    private static AudioVoiceOptions StartImmediately(AudioVoiceOptions? options)
        => (options ?? new AudioVoiceOptions()) with { StartImmediately = true };

    #endregion
}