using OSK.Hexagonal.MetaData;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Ports;

/// <summary>
/// Plays the audio of one voice at a position in the game.
/// </summary>
[HexagonalIntegration(HexagonalIntegrationType.IntegrationRequired)]
public interface ISpatialAudioPlayer : IAudioPlayer
{
    /// <summary>
    /// Moves the audio.
    /// </summary>
    /// <param name="position">Where the audio is now. It's always 2D or always 3D, as when the player was created.</param>
    void SetSpatialPosition(SpatialPosition position);
}
