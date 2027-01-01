using Godot;
using OSK.Extensions.Petra.Godot;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Godot.Audio;

/// <summary>
/// Converts Godot's vectors for the audio system.
/// </summary>
public static class VectorExtensions
{
    #region ToSpatialPosition

    /// <summary>
    /// Converts a global position in 3D.
    /// </summary>
    /// <param name="position">The global position.</param>
    /// <returns>The same position for the audio system.</returns>
    public static SpatialPosition ToSpatialPosition(this Vector3 position) => new(position.ToNumerics3());

    /// <summary>
    /// Converts a global position in 2D.
    /// </summary>
    /// <param name="position">The global position.</param>
    /// <returns>The same position for the audio system.</returns>
    public static SpatialPosition ToSpatialPosition(this Vector2 position) => new(position.ToNumerics2());

    #endregion
}