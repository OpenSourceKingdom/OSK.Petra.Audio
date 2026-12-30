using Godot;

namespace OSK.Petra.Godot.Audio.Data;

[GlobalClass]
public partial class GodotAudioInformation: Resource
{
    [Export]
    public GodotAudioGroupDescriptor[] GroupDescriptors { get; set; }
}
