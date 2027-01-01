namespace OSK.Petra.Audio.Models;

/// <summary>
/// Audio that comes from a file.
/// </summary>
public sealed record AudioFileReference : AudioReference
{
    #region Constructors

    /// <summary>
    /// Refers to a file.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    public AudioFileReference(string path)
    {
        Path = path;
    }

    #endregion

    #region Api

    /// <summary>
    /// The path of the file.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// The name of the file, with its extension.
    /// </summary>
    public string Name => Path[(Path.LastIndexOfAny(['/', '\\']) + 1)..];

    /// <summary>
    /// The size of the file in bytes, or null if the engine doesn't know it.
    /// </summary>
    public long? Size { get; init; }

    #endregion
}