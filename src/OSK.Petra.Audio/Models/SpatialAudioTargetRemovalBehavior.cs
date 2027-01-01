namespace OSK.Petra.Audio.Models;

/// <summary>
/// What happens to a voice when the entity it follows is removed.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Looping audio always stops, because it would never finish.</item>
/// </list>
/// </remarks>
public enum SpatialAudioTargetRemovalBehavior
{
    /// <summary>
    /// The voice stops.
    /// </summary>
    Stop,

    /// <summary>
    /// The voice plays to its end where the entity last was.
    /// </summary>
    FinishAtLastPosition
}
