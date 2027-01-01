using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Options;

/// <summary>
/// Options for the audio system.
/// </summary>
public class AudioOptions
{
    #region Api

    /// <summary>
    /// How many voices can play at once in the whole game. If the engine allows fewer, the engine's limit is used.
    /// </summary>
    public int MaxVoices { get; set; } = 32;

    /// <summary>
    /// What to do at that limit when priorities are equal.
    /// </summary>
    public AudioLimitStrategy LimitStrategy { get; set; }

    #endregion
}
