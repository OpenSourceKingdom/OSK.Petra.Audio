using Godot;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.DependencyInjection.Attributes;
using OSK.Petra.Godot.Audio.Internal;
using System;
using System.Collections.Generic;

namespace OSK.Petra.Godot.Audio;

/// <summary>
/// Plays the audio in Godot, with the groups that are configured in the inspector.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Add one to the game and keep it for as long as the game runs, such as in an autoload scene. Audio stops if it's removed.</item>
/// <item>It updates the audio system every frame, so the game doesn't have to. For that, the system must be injected into it. Game modules do this for their nodes.</item>
/// <item>It keeps running while the scene tree is paused, so that menus can play audio. Use <see cref="IAudioSystem.PauseGroups"/> to pause audio.</item>
/// </list>
/// </remarks>
[GlobalClass]
public partial class AudioEngine : Node, IAudioEngine
{
    #region Variables

    [Export]
    private AudioGroupDefinitionResource[] _groups = [];

    [Inject]
    private IAudioSystem AudioSystem { get; set; }

    private bool _hasReportedMissingSystem;

    #endregion

    #region Node Overrides

    /// <inheritdoc/>
    public override void _EnterTree()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <inheritdoc/>
    public override void _Process(double delta)
    {
        if (AudioSystem is not null)
        {
            AudioSystem.Update(TimeSpan.FromSeconds(delta));
            return;
        }

        // Audio would still be heard, but nothing would notice that it ended, so the cause would be hard to find
        if (!_hasReportedMissingSystem && GetChildCount() > 0)
        {
            _hasReportedMissingSystem = true;
            GD.PushError($"The {nameof(AudioEngine)} node plays audio but can't update the audio system. Inject its dependencies after creating the services.");
        }
    }

    #endregion

    #region IAudioEngine


    /// <inheritdoc/>
    public IReadOnlyCollection<IAudioGroupDefinition> Groups => _groups ?? [];

    /// <inheritdoc/>
    public int? MaxVoices => null;

    /// <inheritdoc/>
    public Output<AudioInformation> GetInformation(IAudioDefinition audio)
    {
        if (audio is not AudioDefinitionResource resource)
        {
            return InvalidDefinition().As<AudioInformation>();
        }

        return resource.GetInformation() is { } information
            ? Out.Success(information)
            : MissingAudio(resource).As<AudioInformation>();
    }

    /// <inheritdoc/>
    public Output<IAudioPlayer> CreatePlayer(IAudioDefinition audio)
    {
        var streamOutput = GetStream(audio);
        if (!streamOutput.IsSuccessful)
        {
            return streamOutput.As<IAudioPlayer>();
        }

        var player = new AudioStreamPlayer { Stream = streamOutput.Data, Bus = audio.Group.Name };
        AddChild(player);

        return Out.Success<IAudioPlayer>(new NonSpatialAudioPlayer(player));
    }

    /// <inheritdoc/>
    public Output<ISpatialAudioPlayer> CreateSpatialPlayer(IAudioDefinition audio, SpatialPosition position)
    {
        var streamOutput = GetStream(audio);
        if (!streamOutput.IsSuccessful)
        {
            return streamOutput.As<ISpatialAudioPlayer>();
        }

        var maxDistance = ((AudioDefinitionResource)audio).MaxDistance;
        ISpatialAudioPlayer player;
        if (position.Is2D)
        {
            var player2D = new AudioStreamPlayer2D { Stream = streamOutput.Data, Bus = audio.Group.Name };
            player2D.MaxDistance = maxDistance > 0 ? maxDistance : player2D.MaxDistance;
            AddChild(player2D);
            player = new Spatial2DAudioPlayer(player2D);
        }
        else
        {
            var player3D = new AudioStreamPlayer3D { Stream = streamOutput.Data, Bus = audio.Group.Name };
            player3D.MaxDistance = maxDistance > 0 ? maxDistance : player3D.MaxDistance;
            AddChild(player3D);
            player = new Spatial3DAudioPlayer(player3D);
        }

        player.SetSpatialPosition(position);

        return Out.Success(player);
    }

    /// <inheritdoc/>
    public Output ApplyGroup(IAudioGroup group)
    {
        var busIndex = AudioServer.GetBusIndex(group.Name.Name);
        if (busIndex < 0)
        {
            return MissingBus(group.Name);
        }

        AudioServer.SetBusVolumeLinear(busIndex, group.Volume);
        AudioServer.SetBusMute(busIndex, group.IsMuted);

        return Out.Success();
    }

    #endregion

    #region Helpers

    private Output<AudioStream> GetStream(IAudioDefinition audio)
    {
        if (!IsInsideTree())
        {
            return Out.InvalidRequest<AudioStream>($"The {nameof(AudioEngine)} node isn't in the scene tree.");
        }
        if (audio is not AudioDefinitionResource resource)
        {
            return InvalidDefinition().As<AudioStream>();
        }

        // Godot would play it on the Master bus instead, where the volume of the group doesn't apply
        if (AudioServer.GetBusIndex(audio.Group.Name) < 0)
        {
            return MissingBus(audio.Group).As<AudioStream>();
        }

        return resource.GetPlayableStream() is { } stream
            ? Out.Success(stream)
            : MissingAudio(resource).As<AudioStream>();
    }

    private static Output InvalidDefinition() => Out.InvalidRequest($"It must be an {nameof(AudioDefinitionResource)}.");

    private static Output MissingAudio(AudioDefinitionResource resource)
        => Out.DataNotFound(string.IsNullOrEmpty(resource.StreamPath)
            ? "It has no audio."
            : $"Its audio file is missing or isn't audio: {resource.StreamPath}");

    private static Output MissingBus(string bus)
        => Out.DataNotFound($"There's no audio bus named \"{bus}\". Add it to the project's audio bus layout.");

    #endregion
}
