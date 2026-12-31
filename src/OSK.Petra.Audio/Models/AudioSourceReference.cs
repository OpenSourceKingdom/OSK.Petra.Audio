namespace OSK.Petra.Audio.Models;

/// <summary>
/// Audio that has no file of its own, such as audio that was created in code.
/// </summary>
public sealed record AudioSourceReference : AudioReference
{
    #region Constructors

    /// <summary>
    /// Refers to the audio itself.
    /// </summary>
    /// <param name="source">The engine's object for the audio.</param>
    public AudioSourceReference(object source)
    {
        Source = source;
    }

    #endregion

    #region Api

    /// <summary>
    /// The engine's object for the audio, such as an AudioStream in Godot.
    /// </summary>
    public object Source { get; }

    #endregion
}