using Godot;

namespace OSK.Petra.Godot.Audio.Data;

[Tool]
[GlobalClass]
public partial class GodotAudioGroupName: Resource
{
	#region Variables

	[Export]
	public string Name { get; set; }

	#endregion
}
