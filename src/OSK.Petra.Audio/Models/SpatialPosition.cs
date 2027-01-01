using System.Numerics;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// A 2D or 3D position in the game.
/// </summary>
public readonly struct SpatialPosition
{
    #region Constructors

    /// <summary>
    /// Creates a 2D position.
    /// </summary>
    /// <param name="position">The position.</param>
    public SpatialPosition(Vector2 position)
    {
        Value = new Vector3(position, 0);
        Is2D = true;
    }

    /// <summary>
    /// Creates a 3D position.
    /// </summary>
    /// <param name="position">The position.</param>
    public SpatialPosition(Vector3 position)
    {
        Value = position;
        Is2D = false;
    }

    #endregion

    #region Api

    /// <summary>
    /// The position. In 2D, Z is always 0.
    /// </summary>
    public Vector3 Value { get; }

    /// <summary>
    /// Whether the position is in 2D.
    /// </summary>
    public bool Is2D { get; }

    #endregion

    #region Operators

    /// <summary>
    /// Creates a 2D position.
    /// </summary>
    public static implicit operator SpatialPosition(Vector2 position) => new(position);

    /// <summary>
    /// Creates a 3D position.
    /// </summary>
    public static implicit operator SpatialPosition(Vector3 position) => new(position);

    #endregion
}