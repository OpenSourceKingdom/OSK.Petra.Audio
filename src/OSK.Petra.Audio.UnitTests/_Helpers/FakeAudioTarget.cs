using OSK.Petra.Audio.Models;
using System.Numerics;

namespace OSK.Petra.Audio.UnitTests._Helpers;

public class FakeAudioTarget : IAudioTarget
{
    #region Api

    /// <summary>
    /// Where the target is, or null once it's removed.
    /// </summary>
    public Vector3? Position { get; set; } = Vector3.Zero;

    #endregion

    #region IAudioTarget

    public SpatialPosition? GetSpatialPosition() => Position is { } position ? new SpatialPosition(position) : null;

    #endregion
}
