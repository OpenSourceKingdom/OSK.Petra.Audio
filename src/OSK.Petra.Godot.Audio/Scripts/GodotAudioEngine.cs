using Godot;
using OSK.Extensions.Petra.Godot;
using System;
using System.Collections.Generic;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Data;
using OSK.Petra.Godot.Audio.Internal.Services;

namespace OSK.Petra.Godot.Audio.Scripts;

public partial class GodotAudioEngine : Node, IAudioEngine
{
	#region Nested

	private readonly record struct GodotSpatialModeTracker(Node Tracker, Node AudioPlayer);

	#endregion

	#region Variables

	[Export]
	private GodotAudioInformation _audioInformation;

	private readonly List<GodotSpatialModeTracker> _spatialModeTrackers = [];

	#endregion

	#region Godot Overrides

	public override void _Ready()
	{
		ArgumentNullException.ThrowIfNull(_audioInformation);
	}

	#endregion

	#region IAudioEngine

	public IEnumerable<IAudioGroupDescriptor> GetAudioGroupDescriptors()
	{
		if (_audioInformation?.GroupDescriptors is null || _audioInformation.GroupDescriptors.Length is 0)
		{
			GD.PrintRich("[color=yellow]⚠ Godot Audio Engine:[/color] Audio Information is not set, the engine will use a default group for all sounds.");
			return [];
		}
		return _audioInformation.GroupDescriptors;
	}

	public IAudioPlayer CreateAudioPlayer(AudioConfiguration configuration)
	{
		AudioStream audioStream = null;

		switch (configuration.AudioTarget)
		{
			case AudioAssetTarget assetTarget:
				audioStream = assetTarget.AudioAsset as AudioStream;
				break;
			case AudioPathTarget pathTarget:
				audioStream = ResourceLoader.Load<AudioStream>(pathTarget.ResourcePath);
				break;
		}

		if (audioStream is null)
		{
			throw new InvalidOperationException($"Either the audio asset, path, or audio target type was invalid.");
		}

		IAudioPlayer audioPlayer;
		switch (configuration.AudioMode)
		{

			case SpatialAudioMode<System.Numerics.Vector2> audio2D:
				var audioNode2D = new AudioStreamPlayer2D()
				{
					Stream = audioStream,
					GlobalPosition = audio2D.GetPosition().ToGodot2(),
					MaxDistance = audio2D.MaxDistance
				};
				AddChild(audioNode2D);

				if (audio2D is GodotSpatial2DModeTracker tracker2D)
				{
					_spatialModeTrackers.Add(new GodotSpatialModeTracker(tracker2D.Tracker, audioNode2D));
				}

				audioPlayer = new GodotSpatial2DAudioPlayer(audioNode2D, configuration.Persistence);
				break;
			case SpatialAudioMode<System.Numerics.Vector3> audio3D:
				var audioNode3D = new AudioStreamPlayer3D()
				{
					Stream = audioStream,
					GlobalPosition = audio3D.GetPosition().ToGodot3(),
					MaxDistance = audio3D.MaxDistance
				};
				AddChild(audioNode3D);

				if (audio3D is GodotSpatial3DModeTracker tracker3D)
				{
					_spatialModeTrackers.Add(new GodotSpatialModeTracker(tracker3D.Tracker, audioNode3D));
				}

				audioPlayer = new GodotSpatial3DAudioPlayer(audioNode3D, configuration.Persistence);
				break;
			default:
				var audioNode = new AudioStreamPlayer()
				{
					Stream = audioStream
				};
				AddChild(audioNode);

				audioPlayer = new GodotNonSpatialAudioStreamPlayer(audioNode, configuration.Persistence);
				break;
		}

		return audioPlayer;
	}

	#endregion

	#region Godot Overrides

	public override void _Process(double delta)
	{
		for (var index = 0; index < _spatialModeTrackers.Count; index++)
		{
			var spatialModeTracker = _spatialModeTrackers[index];
			if (!IsInstanceValid(spatialModeTracker.Tracker))
			{
				_spatialModeTrackers.RemoveAt(index);
				index--;
				continue;
			}

			switch (spatialModeTracker.AudioPlayer)
			{
				case AudioStreamPlayer2D audioPlayer2D:
					audioPlayer2D.GlobalPosition = ((Node2D)spatialModeTracker.Tracker).GlobalPosition;
					break;
				case AudioStreamPlayer3D audioPlayer3D:
					audioPlayer3D.GlobalPosition = ((Node3D)spatialModeTracker.Tracker).GlobalPosition;
					break;
			}
		}
	}

	#endregion
}
