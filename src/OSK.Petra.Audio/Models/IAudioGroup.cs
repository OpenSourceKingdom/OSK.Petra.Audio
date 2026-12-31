namespace OSK.Petra.Audio.Models;

/// <summary>
/// A group of audio that's controlled together, such as music or voice chat.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Changes apply immediately to every voice in the group, and to voices that start later. The volume of each voice itself stays the same.</item>
/// <item><see cref="AudioGroupName.Master"/> controls every other group, on top of their own volume and mute.</item>
/// <item>Pausing and resuming do nothing for a group that doesn't allow pausing, and a warning is logged.</item>
/// <item>Playing continues every paused voice in the group, including those that the game paused itself. Resuming leaves those paused.</item>
/// <item>Playing, stopping and resetting apply to the voices that are active at that moment.</item>
/// </list>
/// </remarks>
public interface IAudioGroup : IAudioHandler
{
    /// <summary>
    /// The name of the group.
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
    /// Whether the group itself is silent. It stays the same while Master is muted.
    /// </summary>
    bool IsMuted { get; set; }

    /// <summary>
    /// Whether the group is paused. For Master, whether every group that allows pausing is paused.
    /// </summary>
    bool IsPaused { get; }

    /// <summary>
    /// Whether this is the group that holds every other group.
    /// </summary>
    bool IsMaster { get; }
}
