namespace OSK.Petra.Audio.Models;

/// <summary>
/// What a voice is doing, or how it ended.
/// </summary>
public enum AudioState
{
    /// <summary>
    /// It hasn't been started yet, the game stopped it, or its target was removed.
    /// </summary>
    Stopped,

    /// <summary>
    /// It's playing.
    /// </summary>
    Playing,

    /// <summary>
    /// The voice or its group is paused.
    /// </summary>
    Paused,

    /// <summary>
    /// It played to the end.
    /// </summary>
    Finished,

    /// <summary>
    /// Another voice took its place at a limit, or the engine couldn't continue it.
    /// </summary>
    Interrupted,

    /// <summary>
    /// It didn't start, because of a limit or repeat delay.
    /// </summary>
    Skipped
}
