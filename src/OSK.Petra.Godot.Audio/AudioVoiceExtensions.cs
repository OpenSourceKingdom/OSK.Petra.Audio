using Godot;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Godot.Audio;

/// <summary>
/// Controls voices with Godot's positions.
/// </summary>
public static class AudioVoiceExtensions
{
    #region SetSpatialPosition

    /// <summary>
    /// Moves a voice to a fixed position in 3D. If it was following a node, it stops following it.
    /// </summary>
    /// <param name="voice">The voice to move.</param>
    /// <param name="position">The global position.</param>
    /// <returns>An error if the voice is in 2D.</returns>
    public static Output SetSpatialPosition(this ISpatialAudioVoice voice, Vector3 position)
        => voice.SetSpatialPosition(position.ToSpatialPosition());

    /// <summary>
    /// Moves a voice to a fixed position in 2D. If it was following a node, it stops following it.
    /// </summary>
    /// <param name="voice">The voice to move.</param>
    /// <param name="position">The global position.</param>
    /// <returns>An error if the voice is in 3D.</returns>
    public static Output SetSpatialPosition(this ISpatialAudioVoice voice, Vector2 position)
        => voice.SetSpatialPosition(position.ToSpatialPosition());

    #endregion
}
