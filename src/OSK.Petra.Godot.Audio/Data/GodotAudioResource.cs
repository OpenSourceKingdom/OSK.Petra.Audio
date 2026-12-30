using Godot;

namespace OSK.Petra.Godot.Audio.Data;

[Tool]
[GlobalClass]
public partial class GodotAudioResource: Resource
{
	#region Variables

	[Export]
	private GodotAudioGroupName _audioGroupName;

	[Export]
	private AudioStream _audioStream;

	[Export]
	private bool _loop;

	#endregion

	#region Public

	public string AudioGroupName => _audioGroupName.Name;

	public AudioStream AudioStream => _audioStream;

	public bool Loop => _loop;

	#endregion
}
