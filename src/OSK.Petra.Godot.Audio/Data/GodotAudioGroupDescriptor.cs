using Godot;
using OSK.Petra.Godot.Primitives.Data.Nullables;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;

namespace OSK.Petra.Godot.Audio.Data;

[GlobalClass]
[Tool]
public partial class GodotAudioGroupDescriptor: Resource, IAudioGroupDescriptor
{
    #region Variables

    [Export]
    public GodotAudioGroupName AudioGroupName { get; set; }

    [Export]
    public string DisplayName { get; set; }

    [Export]
    public string Description { get; set; }

    [Export]
    public bool IsMaster { get; set; }

    [Export]
    public bool IsDefault { get; set; }

    [Export]
    public bool AllowPausing { get; set; } = true;

    [Export]
    public float DefaultVolumeLevel { get; set; }

    [Export]
    public NullableInt MaxConcurrentAudio { get; set; }

    #endregion

    #region IAudioGroupDescriptor

    public AudioGroupName Name => AudioGroupName.Name;

    public AudioGroupOptions Options => new()
    {
        IsDefault = IsDefault,
        IsMaster = IsMaster,
        IsPausable = AllowPausing,
        DefaultVolume = DefaultVolumeLevel,
        MaxConcurrentAudio = MaxConcurrentAudio
    };

    #endregion
}