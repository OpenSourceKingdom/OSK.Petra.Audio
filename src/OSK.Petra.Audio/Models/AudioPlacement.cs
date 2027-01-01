namespace OSK.Petra.Audio.Models;

/// <summary>
/// Where audio plays in the game: at a fixed position, or following a target.
/// </summary>
public sealed class AudioPlacement
{
    #region Constructors

    private AudioPlacement(SpatialPosition? position, IAudioTarget? target)
    {
        Position = position;
        Target = target;
    }

    #endregion

    #region Api

    /// <summary>
    /// The fixed position, or null if the audio follows a target.
    /// </summary>
    public SpatialPosition? Position { get; }

    /// <summary>
    /// The target to follow, or null if the audio plays at a fixed position.
    /// </summary>
    public IAudioTarget? Target { get; }

    /// <summary>
    /// Places audio at a fixed position.
    /// </summary>
    /// <param name="position">The position.</param>
    public static AudioPlacement At(SpatialPosition position) => new(position, null);

    /// <summary>
    /// Makes audio follow a target until the audio ends or the target is removed.
    /// </summary>
    /// <param name="target">The target to follow.</param>
    public static AudioPlacement Following(IAudioTarget target) => new(null, target);

    #endregion
}
