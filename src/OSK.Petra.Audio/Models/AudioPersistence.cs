namespace OSK.Petra.Audio.Models;

/// <summary>
/// Represents the persistence behavior of an audio player and the ownership of its lifecycle.
/// </summary>
public enum AudioPersistence
{
    /// <summary>
    /// The audio engine will automatically restart the audio playback when it finishes.
    /// </summary>
    Loop,

    /// <summary>
    /// The audio engine will play the audio once and then automatically free the audio player upon completion; i.e. delete the resource when done.
    /// </summary>
    OneShot,

    /// <summary>
    /// Represents an audio player that is manually managed by the user. 
    /// The audio engine will only create the audio player, and it is the user's responsibility to manage its lifecycle.
    /// </summary>
    UserManaged
}
