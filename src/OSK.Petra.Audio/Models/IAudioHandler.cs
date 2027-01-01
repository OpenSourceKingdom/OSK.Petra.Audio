using OSK.Operations.Outputs.Models;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// Handles audio that's playing: a single voice, or everything in a group.
/// </summary>
public interface IAudioHandler
{
    /// <summary>
    /// The volume from 0 to 1. Values outside of that are clamped, and one above 1 is logged as a warning.
    /// </summary>
    float Volume { get; set; }

    /// <summary>
    /// Whether anything is playing right now. It's false while paused.
    /// </summary>
    bool IsPlaying { get; }

    /// <summary>
    /// Plays the audio, or continues it if it's paused. What's already playing isn't changed.
    /// </summary>
    /// <returns>An error if it can't be played.</returns>
    Output Play();

    /// <summary>
    /// Pauses what's playing.
    /// </summary>
    void Pause();

    /// <summary>
    /// Continues from where it was paused.
    /// </summary>
    void Resume();

    /// <summary>
    /// Goes back to the beginning, without changing whether it's playing or paused.
    /// </summary>
    void Reset();

    /// <summary>
    /// Stops what's playing or paused.
    /// </summary>
    void Stop();
}
