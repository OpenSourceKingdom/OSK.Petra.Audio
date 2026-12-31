using System;

namespace OSK.Petra.Audio.Models;

/// <summary>
/// Describes the audio that a voice plays.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>This never changes while a voice plays. How far it is comes from <see cref="IAudioVoice.PlaybackTime"/>.</item>
/// </list>
/// </remarks>
public sealed record AudioInformation
{
    #region Constructors

    /// <summary>
    /// Describes audio.
    /// </summary>
    /// <param name="reference">Where the audio comes from.</param>
    public AudioInformation(AudioReference reference)
    {
        Reference = reference;
    }

    #endregion

    #region Api

    /// <summary>
    /// Where the audio comes from: an <see cref="AudioFileReference"/> or an <see cref="AudioSourceReference"/>.
    /// </summary>
    public AudioReference Reference { get; }

    /// <summary>
    /// How long the audio is, or null if the engine doesn't know it, such as for audio that picks a random clip.
    /// </summary>
    public TimeSpan? Length { get; init; }

    #endregion
}