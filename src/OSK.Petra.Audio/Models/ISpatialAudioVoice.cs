using OSK.Operations.Outputs.Models;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// Audio that plays at a position in the game.
/// </summary>
public interface ISpatialAudioVoice : IAudioVoice
{
    /// <summary>
    /// Where the voice is.
    /// </summary>
    SpatialPosition SpatialPosition { get; }

    /// <summary>
    /// Moves the voice to a fixed position. If it was following a target, it stops following it.
    /// </summary>
    /// <param name="position">The position.</param>
    /// <returns>An error if the voice is in 2D and the position in 3D, or the other way around.</returns>
    Output SetSpatialPosition(SpatialPosition position);
}
