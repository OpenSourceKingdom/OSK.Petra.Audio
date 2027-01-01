using Godot;
using OSK.Petra.Audio.Models;
using OSK.Petra.Godot.Primitives.Data.Nullables;

namespace OSK.Petra.Godot.Audio.Data;

/// <summary>
/// A group of audio that's configured in the inspector.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>The group plays on the audio bus with the same name, which is created when the game runs if there isn't one. The group's volume replaces that of the bus.</item>
/// <item>The group Master always exists. Only create one to change its display name, description or default volume.</item>
/// </list>
/// </remarks>
[Tool]
[GlobalClass]
public partial class AudioGroupDefinitionResource : Resource, IAudioGroupDefinition
{
    #region Variables

    /// <summary>
    /// The name of the group.
    /// </summary>
    [Export]
    public string GroupName { get; set; } = "";

    /// <summary>
    /// The name to show to players. If it's empty, the group name is used.
    /// </summary>
    [Export]
    public string DisplayName { get; set; } = "";

    /// <summary>
    /// Tells players what the group is for. If it's empty, the group has no description.
    /// </summary>
    [Export(PropertyHint.MultilineText)]
    public string Description { get; set; } = "";

    /// <summary>
    /// The volume until the game sets another one.
    /// </summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float DefaultVolume { get; set; } = 1;

    /// <summary>
    /// Whether the group can be paused, such as by a pause menu.
    /// </summary>
    [Export]
    public bool AllowPausing { get; set; } = true;

    /// <summary>
    /// The priority of the group's audio, unless an audio sets its own. Higher is more important.
    /// </summary>
    [Export]
    public int Priority { get; set; }

    /// <summary>
    /// How many of the group's voices can play at once. If it's empty, the group has no limit of its own.
    /// </summary>
    [Export]
    public NullableInt MaxVoices { get; set; }

    /// <summary>
    /// What to do at the group's limit, or at the limit of one of its audios, when priorities are equal.
    /// </summary>
    [Export]
    public AudioLimitStrategy LimitStrategy { get; set; }

    #endregion

    #region IAudioGroupDefinition

    AudioGroupName IAudioGroupDefinition.Name => GroupName;

    string IAudioGroupDefinition.DisplayName => string.IsNullOrWhiteSpace(DisplayName) ? GroupName : DisplayName;

    string IAudioGroupDefinition.Description => string.IsNullOrWhiteSpace(Description) ? null : Description;

    int? IAudioGroupDefinition.MaxVoices => MaxVoices;

    #endregion
}