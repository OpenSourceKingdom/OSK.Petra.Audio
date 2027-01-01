using OSK.Hexagonal.MetaData;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using System;
using System.Collections.Generic;

namespace OSK.Petra.Audio.Ports;

/// <summary>
/// The entry point for creating voices and controlling audio.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Use it from the game's main thread, and call <see cref="Update"/> once every frame.</item>
/// <item>To create a voice and start it in one call, use the <c>Play</c> methods of <see cref="AudioSystemExtensions"/>.</item>
/// <item>Errors from creating and playing voices are returned and logged, so callers can ignore them. An error that keeps repeating is only logged once.</item>
/// <item>Using a group that doesn't exist throws an exception, because it's a mistake in the game's code or setup.</item>
/// </list>
/// </remarks>
[HexagonalIntegration(HexagonalIntegrationType.LibraryProvided, HexagonalIntegrationType.ConsumerPointOfEntry)]
public interface IAudioSystem
{
    /// <summary>
    /// The groups of the game, to control all the audio of one of them, or to go through them such as for volume sliders.
    /// </summary>
    IAudioGroupCollection Groups { get; }

    /// <summary>
    /// Creates a voice that's heard everywhere. Unless the options start it, it waits until it's played.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>If it's started but held back by a limit or repeat delay, that isn't an error. The state of the voice is <see cref="AudioState.Skipped"/>.</item>
    /// </list>
    /// </remarks>
    /// <param name="audio">The audio to play.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    Output<IAudioVoice> CreateVoice(IAudioDefinition audio, AudioVoiceOptions? options = null);

    /// <summary>
    /// Creates a voice at a position in the game. Unless the options start it, it waits until it's played.
    /// </summary>
    /// <param name="audio">The audio to play.</param>
    /// <param name="placement">Where to play it.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played or its target has already been removed.</returns>
    Output<ISpatialAudioVoice> CreateVoice(IAudioDefinition audio, AudioPlacement placement, AudioVoiceOptions? options = null);

    /// <summary>
    /// Pauses groups. Without names, or with <see cref="AudioGroupName.Master"/>, that's every group that allows pausing.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A group is either paused or not, so pausing it twice still takes one <see cref="ResumeGroups"/>.</item>
    /// <item>Only voices from this system are paused, not the audio of other libraries.</item>
    /// <item>Naming a group that doesn't allow pausing logs a warning, and it keeps playing.</item>
    /// </list>
    /// </remarks>
    /// <param name="groups">The names of the groups.</param>
    /// <exception cref="KeyNotFoundException">Thrown if a group doesn't exist. In that case, none are paused.</exception>
    void PauseGroups(params AudioGroupName[] groups);

    /// <summary>
    /// Resumes groups, so that their voices continue from where they were paused. Without names, or with
    /// <see cref="AudioGroupName.Master"/>, that's every group that allows pausing.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A voice that the game paused itself stays paused.</item>
    /// </list>
    /// </remarks>
    /// <param name="groups">The names of the groups.</param>
    /// <exception cref="KeyNotFoundException">Thrown if a group doesn't exist. In that case, none are resumed.</exception>
    void ResumeGroups(params AudioGroupName[] groups);

    /// <summary>
    /// Moves voices that follow a target, repeats looping audio, and ends the voices that have finished.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Call it once every frame, including while the game is paused. An engine integration can do this for the game, as the one for Godot does.</item>
    /// </list>
    /// </remarks>
    /// <param name="deltaTime">The time since the last update.</param>
    void Update(TimeSpan deltaTime);
}