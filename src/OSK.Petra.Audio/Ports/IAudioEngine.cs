using OSK.Hexagonal.MetaData;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using System.Collections.Generic;

namespace OSK.Petra.Audio.Ports;

/// <summary>
/// Plays audio with a game engine.
/// </summary>
[HexagonalIntegration(HexagonalIntegrationType.IntegrationRequired)]
public interface IAudioEngine
{
    /// <summary>
    /// The groups of the game. They're read once, when the audio system is created.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Master always exists, and only has to be included to change its display name, description or default volume.</item>
    /// </list>
    /// </remarks>
    IReadOnlyCollection<IAudioGroupDefinition> Groups { get; }

    /// <summary>
    /// The most voices that should play at once, or null if there's no fixed limit.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>One more may exist for a moment, because a voice is only replaced after the new one has started.</item>
    /// </list>
    /// </remarks>
    int? MaxVoices { get; }

    /// <summary>
    /// Describes an audio, without playing it.
    /// </summary>
    /// <param name="audio">The audio.</param>
    /// <returns>What the engine knows about it, or an error if the audio isn't available.</returns>
    Output<AudioInformation> GetInformation(IAudioDefinition audio);

    /// <summary>
    /// Creates a player for audio that's heard everywhere, without starting it.
    /// </summary>
    /// <param name="audio">The audio to play.</param>
    /// <returns>The player, or an error if the audio can't be played, such as when a file is missing.</returns>
    Output<IAudioPlayer> CreatePlayer(IAudioDefinition audio);

    /// <summary>
    /// Creates a player for audio at a position in the game, without starting it.
    /// </summary>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">Where to play it.</param>
    /// <returns>The player, or an error if the audio can't be played, such as when a file is missing.</returns>
    Output<ISpatialAudioPlayer> CreateSpatialPlayer(IAudioDefinition audio, SpatialPosition position);

    /// <summary>
    /// Applies the volume and mute of a group to all of its audio, including audio from other libraries.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>For Master, that's all of the game's audio, on top of the other groups.</item>
    /// <item>Pausing isn't applied here. Each player is paused with <see cref="IAudioPlayer.SetPaused"/>.</item>
    /// </list>
    /// </remarks>
    /// <param name="group">The group with the state to apply.</param>
    /// <returns>An error if the engine doesn't have the group.</returns>
    Output ApplyGroup(IAudioGroup group);
}
