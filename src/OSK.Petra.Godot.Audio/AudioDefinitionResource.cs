using Godot;
using OSK.Petra.Audio.Models;
using OSK.Petra.Godot.Audio.Internal;
using OSK.Petra.Godot.Primitives.Data.Nullables;
using System;

namespace OSK.Petra.Godot.Audio;

/// <summary>
/// Audio that's configured in the inspector, or created in code to play a single stream.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Without an <see cref="AudioName"/>, the audio is identified by its own path, or else by that of its stream. Resources that are created in code for the same file then share their limit and repeat delay.</item>
/// <item>If neither has a path, such as for a stream that was created in code, keep one resource to play it several times. A new one counts as other audio.</item>
/// </list>
/// </remarks>
[GlobalClass]
public partial class AudioDefinitionResource : Resource, IAudioDefinition
{
    #region Variables

    /// <summary>
    /// The name that identifies the audio in logs, and for its limit and repeat delay. If it's empty, the path of the resource or stream is used.
    /// </summary>
    [Export]
    public string AudioName { get; set; } = "";

    /// <summary>
    /// The group that the audio belongs to.
    /// </summary>
    [Export]
    public AudioGroupDefinitionResource Group { get; set; }

    /// <summary>
    /// The audio to play. Use an <see cref="AudioStreamRandomizer"/> for several clips or a random pitch and volume.
    /// </summary>
    [Export]
    public AudioStream Stream { get; set; }

    /// <summary>
    /// The file to load when it's first needed, for content that may not be installed. It's only used without a <see cref="Stream"/>.
    /// </summary>
    [Export(PropertyHint.File)]
    public string StreamPath { get; set; } = "";

    /// <summary>
    /// Whether the audio repeats until it's stopped.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>For WAV, Ogg Vorbis and MP3 files, this replaces the loop setting of the file, and there's no gap between repeats.</item>
    /// <item>Other audio, such as an <see cref="AudioStreamRandomizer"/>, is started again after it finishes. Turn off looping in its clips, or they never finish.</item>
    /// </list>
    /// </remarks>
    [Export]
    public bool IsLooping { get; set; }

    /// <summary>
    /// How important the audio is at a limit. If it's empty, the group's priority is used.
    /// </summary>
    [Export]
    public NullableInt Priority { get; set; }

    /// <summary>
    /// How many voices can play this audio at once. If it's empty, the audio has no limit of its own.
    /// </summary>
    [Export]
    public NullableInt MaxVoices { get; set; }

    /// <summary>
    /// The seconds after this audio starts before it can start again, or 0 to never hold it back. For example, picking up ten coins at
    /// once then plays one coin sound instead of ten.
    /// </summary>
    [Export]
    public float RepeatDelaySeconds { get; set; }

    /// <summary>
    /// What happens to the audio when the node it follows is removed.
    /// </summary>
    [Export]
    public SpatialAudioTargetRemovalBehavior WhenTargetRemoved { get; set; }

    /// <summary>
    /// How far away audio with a position can be heard, or 0 for Godot's default.
    /// </summary>
    [Export]
    public float MaxDistance { get; set; }

    private AudioStream _loadedStream;
    private AudioStream _playableStream;
    private (AudioStream Stream, bool IsLooping) _playableSource;

    #endregion

    #region Constructors

    /// <summary>
    /// Creates empty audio, to configure in the inspector or with its properties.
    /// </summary>
    public AudioDefinitionResource()
    {
    }

    /// <summary>
    /// Creates audio for a stream, with the default settings.
    /// </summary>
    /// <param name="stream">The audio to play.</param>
    /// <param name="group">The name of the group that the audio belongs to.</param>
    public AudioDefinitionResource(AudioStream stream, AudioGroupName group)
    {
        Stream = stream;
        Group = new AudioGroupDefinitionResource { GroupName = group.Name };
    }

    #endregion

    #region IAudioDefinition

    AudioName IAudioDefinition.Name => GetAudioName();

    AudioGroupName IAudioDefinition.Group => Group?.GroupName ?? "";

    int? IAudioDefinition.Priority => Priority;

    int? IAudioDefinition.MaxVoices => MaxVoices;

    TimeSpan IAudioDefinition.RepeatDelay => TimeSpan.FromSeconds(RepeatDelaySeconds);

    #endregion

    #region Api

    /// <summary>
    /// Gets the audio with the loop setting of this resource, or null if there's none or its file is missing.
    /// </summary>
    internal AudioStream GetPlayableStream()
    {
        var source = (Stream: Stream ?? LoadStream(), IsLooping);
        if (source.Stream is null)
        {
            return null;
        }

        // Changing the loop setting can take a copy of the audio, so it's kept for the next time
        if (_playableStream is null || _playableSource != source)
        {
            _playableStream = StreamLooping.Apply(source.Stream, IsLooping);
            _playableSource = source;
        }

        return _playableStream;
    }

    /// <summary>
    /// Describes the audio, or returns null if there's none or its file is missing.
    /// </summary>
    internal AudioInformation GetInformation()
    {
        var stream = Stream ?? LoadStream();
        if (stream is null)
        {
            return null;
        }

        // Audio that's saved inside a scene or resource has a path with "::", and no file of its own
        var filePath = string.IsNullOrEmpty(stream.ResourcePath) || stream.ResourcePath.Contains("::") ? null : stream.ResourcePath;

        // Once it has played, a randomizer can report the length of one of its clips
        var length = stream is AudioStreamRandomizer ? 0 : stream.GetLength();

        AudioReference reference = filePath is null
            ? new AudioSourceReference(stream)
            : new AudioFileReference(filePath) { Size = GetFileSize(filePath) };

        return new AudioInformation(reference)
        {
            Length = length > 0 ? TimeSpan.FromSeconds(length) : null
        };
    }

    #endregion

    #region Helpers

    // An exported game only has the imported version of most files, so the size isn't known there
    private static long? GetFileSize(string filePath)
    {
        if (!FileAccess.FileExists(filePath))
        {
            return null;
        }

        using var file = FileAccess.Open(filePath, FileAccess.ModeFlags.Read);

        return file is null ? null : (long)file.GetLength();
    }

    private AudioStream LoadStream()
    {
        if (_loadedStream is null && StreamFileExists())
        {
            _loadedStream = ResourceLoader.Load(StreamPath) as AudioStream;
        }

        return _loadedStream;
    }

    // Godot logs an error every time a missing file is loaded, and even when checking for an unknown uid
    private bool StreamFileExists()
        => !string.IsNullOrEmpty(StreamPath)
            && (!StreamPath.StartsWith("uid://", StringComparison.Ordinal) || ResourceUid.HasId(ResourceUid.TextToId(StreamPath)))
            && ResourceLoader.Exists(StreamPath);

    // Limits and repeat delays need a name, so audio without one uses what Godot knows it by
    private string GetAudioName()
    {
        if (!string.IsNullOrWhiteSpace(AudioName))
        {
            return AudioName;
        }

        foreach (var path in new[] { ResourcePath, Stream?.ResourcePath, StreamPath })
        {
            if (!string.IsNullOrEmpty(path))
            {
                return path;
            }
        }

        return $"{nameof(AudioDefinitionResource)}:{GetInstanceId()}";
    }

    #endregion
}
