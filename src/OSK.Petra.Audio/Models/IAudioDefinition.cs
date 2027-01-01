using System;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// Describes an audio and the rules for playing it.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>An engine integration implements this, along with what the engine needs to play the audio. The one for Godot has a resource for it.</item>
/// <item>Definitions with the same name share their limit and repeat delay.</item>
/// </list>
/// </remarks>
public interface IAudioDefinition
{
    /// <summary>
    /// Identifies the audio. A voice keeps the name that it was created with.
    /// </summary>
    AudioName Name { get; }

    /// <summary>
    /// The group that the audio belongs to.
    /// </summary>
    AudioGroupName Group { get; }

    /// <summary>
    /// Whether the audio repeats until it's stopped.
    /// </summary>
    bool IsLooping { get; }

    /// <summary>
    /// How important the audio is at a limit, or null to use the priority of its group. Higher is more important.
    /// </summary>
    int? Priority { get; }

    /// <summary>
    /// How many voices can play this audio at once, or null for no limit of its own.
    /// </summary>
    int? MaxVoices { get; }

    /// <summary>
    /// The time after this audio starts before it can start again, or zero to never hold it back. For example, picking up ten coins at
    /// once then plays one coin sound instead of ten.
    /// </summary>
    TimeSpan RepeatDelay { get; }

    /// <summary>
    /// What happens to the audio when the entity it follows is removed.
    /// </summary>
    SpatialAudioTargetRemovalBehavior WhenTargetRemoved { get; }
}