namespace OSK.Petra.Audio.Models;

/// <summary>
/// Something that audio can follow, such as a vehicle.
/// </summary>
public interface IAudioTarget
{
    /// <summary>
    /// Gets where the target is. This is called every frame while a voice follows it.
    /// </summary>
    /// <returns>The current position, or null once the target is removed.</returns>
    SpatialPosition? GetSpatialPosition();
}
