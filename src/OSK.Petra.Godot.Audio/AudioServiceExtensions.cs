using Godot;
using OSK.Extensions.Petra.Godot;
using System.Threading;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Data;

namespace OSK.Petra.Godot.Audio;

public static class AudioServiceExtensions
{
    public static IAudioSource CreateAudioSource(this IAudioService audioService, GodotAudioResource audioResource,
        CancellationToken cancellationToken = default)
        => audioService.CreateNonSpatialAudioSource(audioResource.AudioStream, builder => builder
            .WithGroup(audioResource.AudioGroupName)
            .WithPersistence(audioResource.Loop ? AudioPersistence.Loop : AudioPersistence.OneShot)
            .WithCancellation(cancellationToken)
            .AutoStart());

    public static IAudioSource CreateAudioSource(this IAudioService audioService, GodotAudioResource audioResource, Vector2 position,
        CancellationToken cancellationToken = default)
        => audioService.Create2DAudioSource(audioResource.AudioStream, builder => builder
            .WithGroup(audioResource.AudioGroupName)
            .WithSpatialPosition(position.ToNumerics2())
            .WithPersistence(audioResource.Loop ? AudioPersistence.Loop : AudioPersistence.OneShot)
            .WithCancellation(cancellationToken)
            .AutoStart());

    public static IAudioSource CreateAudioSource(this IAudioService audioService, GodotAudioResource audioResource, Node2D audioSource,
        CancellationToken cancellationToken = default)
        => audioService.Create2DAudioSource(audioResource.AudioStream, builder => builder
            .WithGroup(audioResource.AudioGroupName)
            .UseSpatialMode(new GodotSpatial2DModeTracker(audioSource))
            .WithPersistence(audioResource.Loop ? AudioPersistence.Loop : AudioPersistence.OneShot)
            .WithCancellation(cancellationToken)
            .AutoStart());

    public static IAudioSource CreateAudioSource(this IAudioService audioService, GodotAudioResource audioResource, Vector3 position,
        CancellationToken cancellationToken = default)
        => audioService.Create3DAudioSource(audioResource.AudioStream, builder => builder
            .WithGroup(audioResource.AudioGroupName)
            .WithSpatialPosition(position.ToNumerics3())
            .WithPersistence(audioResource.Loop ? AudioPersistence.Loop : AudioPersistence.OneShot)
            .WithCancellation(cancellationToken)
            .AutoStart());

    public static IAudioSource CreateAudioSource(this IAudioService audioService, GodotAudioResource audioResource, Node3D audioSource,
        CancellationToken cancellationToken = default)
        => audioService.Create3DAudioSource(audioResource.AudioStream, builder => builder
            .WithGroup(audioResource.AudioGroupName)
            .UseSpatialMode(new GodotSpatial3DModeTracker(audioSource))
            .WithPersistence(audioResource.Loop ? AudioPersistence.Loop : AudioPersistence.OneShot)
            .WithCancellation(cancellationToken)
            .AutoStart());
}
