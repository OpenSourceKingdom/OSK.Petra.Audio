namespace OSK.Petra.Audio.Models;

/// <summary>
/// What happens to new audio at a limit when the least important voice that's playing has the same priority.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>If the priorities differ, they decide instead: new audio replaces a less important voice, and never a more important one.</item>
/// </list>
/// </remarks>
public enum AudioLimitStrategy
{
    /// <summary>
    /// The new audio doesn't play.
    /// </summary>
    Skip,

    /// <summary>
    /// The new audio replaces the voice that started first.
    /// </summary>
    RemoveOldest
}
