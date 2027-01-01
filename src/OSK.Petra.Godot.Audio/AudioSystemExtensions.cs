using Godot;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;
using OSK.Petra.Godot.Audio.Internal.Services;
using System.Threading;

namespace OSK.Petra.Godot.Audio;

/// <summary>
/// Uses the audio system with Godot's positions and nodes.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Audio that isn't set, such as one that was forgotten in the inspector, returns an error.</item>
/// <item>Creating a voice doesn't start it, unless its options do. Playing does both.</item>
/// </list>
/// </remarks>
public static class AudioSystemExtensions
{
    #region CreateVoiceAt

    /// <summary>
    /// Creates a voice at a fixed position in 3D.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">The global position.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoiceAt(this IAudioSystem system, IAudioDefinition audio, Vector3 position, CancellationToken cancellationToken = default)
        => system.CreateVoice(audio, At(position), cancellationToken);

    /// <summary>
    /// Creates a voice at a fixed position in 3D.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">The global position.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoiceAt(this IAudioSystem system, IAudioDefinition audio, Vector3 position, AudioVoiceOptions options)
        => system.CreateVoice(audio, At(position), options);

    /// <summary>
    /// Creates a voice at a fixed position in 2D.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">The global position.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoiceAt(this IAudioSystem system, IAudioDefinition audio, Vector2 position, CancellationToken cancellationToken = default)
        => system.CreateVoice(audio, At(position), cancellationToken);

    /// <summary>
    /// Creates a voice at a fixed position in 2D.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">The global position.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoiceAt(this IAudioSystem system, IAudioDefinition audio, Vector2 position, AudioVoiceOptions options)
        => system.CreateVoice(audio, At(position), options);

    #endregion

    #region CreateVoiceFollowing

    /// <summary>
    /// Creates a voice that follows a node until it leaves the scene tree.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="node">The node to follow.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoiceFollowing(this IAudioSystem system, IAudioDefinition audio, Node3D node, CancellationToken cancellationToken = default)
        => system.CreateVoice(audio, Following(node), cancellationToken);

    /// <summary>
    /// Creates a voice that follows a node until it leaves the scene tree.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="node">The node to follow.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoiceFollowing(this IAudioSystem system, IAudioDefinition audio, Node3D node, AudioVoiceOptions options)
        => system.CreateVoice(audio, Following(node), options);

    /// <summary>
    /// Creates a voice that follows a node until it leaves the scene tree.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="node">The node to follow.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoiceFollowing(this IAudioSystem system, IAudioDefinition audio, Node2D node, CancellationToken cancellationToken = default)
        => system.CreateVoice(audio, Following(node), cancellationToken);

    /// <summary>
    /// Creates a voice that follows a node until it leaves the scene tree.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="node">The node to follow.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> CreateVoiceFollowing(this IAudioSystem system, IAudioDefinition audio, Node2D node, AudioVoiceOptions options)
        => system.CreateVoice(audio, Following(node), options);

    #endregion

    #region PlayAt

    /// <summary>
    /// Plays audio at a fixed position in 3D.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">The global position.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> PlayAt(this IAudioSystem system, IAudioDefinition audio, Vector3 position, CancellationToken cancellationToken = default)
        => system.Play(audio, At(position), cancellationToken);

    /// <summary>
    /// Plays audio at a fixed position in 3D.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">The global position.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> PlayAt(this IAudioSystem system, IAudioDefinition audio, Vector3 position, AudioVoiceOptions options)
        => system.Play(audio, At(position), options);

    /// <summary>
    /// Plays audio at a fixed position in 2D.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">The global position.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> PlayAt(this IAudioSystem system, IAudioDefinition audio, Vector2 position, CancellationToken cancellationToken = default)
        => system.Play(audio, At(position), cancellationToken);

    /// <summary>
    /// Plays audio at a fixed position in 2D.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="position">The global position.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> PlayAt(this IAudioSystem system, IAudioDefinition audio, Vector2 position, AudioVoiceOptions options)
        => system.Play(audio, At(position), options);

    #endregion

    #region PlayFollowing

    /// <summary>
    /// Plays audio that follows a node until it leaves the scene tree.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="node">The node to follow.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> PlayFollowing(this IAudioSystem system, IAudioDefinition audio, Node3D node, CancellationToken cancellationToken = default)
        => system.Play(audio, Following(node), cancellationToken);

    /// <summary>
    /// Plays audio that follows a node until it leaves the scene tree.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="node">The node to follow.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> PlayFollowing(this IAudioSystem system, IAudioDefinition audio, Node3D node, AudioVoiceOptions options)
        => system.Play(audio, Following(node), options);

    /// <summary>
    /// Plays audio that follows a node until it leaves the scene tree.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="node">The node to follow.</param>
    /// <param name="cancellationToken">Stops and releases the voice when it's cancelled, such as when its level is unloaded.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> PlayFollowing(this IAudioSystem system, IAudioDefinition audio, Node2D node, CancellationToken cancellationToken = default)
        => system.Play(audio, Following(node), cancellationToken);

    /// <summary>
    /// Plays audio that follows a node until it leaves the scene tree.
    /// </summary>
    /// <param name="system">The audio system.</param>
    /// <param name="audio">The audio to play.</param>
    /// <param name="node">The node to follow.</param>
    /// <param name="options">Chooses how the voice is created.</param>
    /// <returns>The voice, or an error if the audio can't be played.</returns>
    public static Output<ISpatialAudioVoice> PlayFollowing(this IAudioSystem system, IAudioDefinition audio, Node2D node, AudioVoiceOptions options)
        => system.Play(audio, Following(node), options);

    #endregion

    #region Helpers

    private static AudioPlacement At(Vector3 position) => AudioPlacement.At(position.ToSpatialPosition());

    private static AudioPlacement At(Vector2 position) => AudioPlacement.At(position.ToSpatialPosition());

    private static AudioPlacement Following(Node node) => AudioPlacement.Following(new NodeAudioTarget(node));

    #endregion
}
