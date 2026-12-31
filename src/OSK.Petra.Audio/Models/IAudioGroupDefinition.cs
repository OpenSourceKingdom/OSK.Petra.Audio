using OSK.Petra.Audio.Options;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// Describes a group and the rules for its audio.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item><see cref="AudioGroupName.Master"/> always exists. Only describe it to change its display name, description or default volume.</item>
/// <item>Master holds groups instead of audio, so its priority isn't used. Its limit is <see cref="AudioOptions.MaxVoices"/>, and setting <see cref="MaxVoices"/> on it is an error.</item>
/// </list>
/// </remarks>
public interface IAudioGroupDefinition
{
    /// <summary>
    /// The name of the group. It's read once, when the audio system is created.
    /// </summary>
    AudioGroupName Name { get; }

    /// <summary>
    /// The name to show to players, such as on a volume slider.
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Tells players what the group is for, such as next to its volume slider. It's null if there's no description.
    /// </summary>
    string? Description { get; }

    /// <summary>
    /// The volume from 0 to 1 until the game sets another one.
    /// </summary>
    float DefaultVolume { get; }

    /// <summary>
    /// Whether the group can be paused.
    /// </summary>
    bool AllowPausing { get; }

    /// <summary>
    /// The priority of the group's audio, unless an audio sets its own. Higher is more important.
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// How many of the group's voices can play at once, or null for no limit of its own.
    /// </summary>
    int? MaxVoices { get; }

    /// <summary>
    /// What to do at the group's limit, or at the limit of one of its audios, when priorities are equal.
    /// </summary>
    AudioLimitStrategy LimitStrategy { get; }
}