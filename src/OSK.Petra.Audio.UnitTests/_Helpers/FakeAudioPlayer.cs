using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Audio.UnitTests._Helpers;

public class FakeAudioPlayer(FakeAudioEngine engine, IAudioDefinition audio, SpatialPosition? position) : ISpatialAudioPlayer
{
    #region Api

    public IAudioDefinition Audio => audio;

    /// <summary>
    /// Where it plays, or null if it's heard everywhere.
    /// </summary>
    public SpatialPosition? Position { get; private set; } = position;

    public float Volume { get; private set; } = -1;

    public bool IsPaused { get; private set; }

    public int SetPausedCount { get; private set; }

    public int PlayCount { get; private set; }

    public int DisposeCount { get; private set; }

    #endregion

    #region IAudioPlayer

    public bool IsPlaying { get; set; }

    public TimeSpan PlaybackTime { get; set; }

    public Output Play()
    {
        if (engine.PlayError is not null)
        {
            return Out.DataNotFound(engine.PlayError);
        }

        IsPlaying = true;
        PlayCount++;

        return Out.Success();
    }

    public void SetVolume(float volume) => Volume = volume;

    public void SetPaused(bool isPaused)
    {
        IsPaused = isPaused;
        SetPausedCount++;
    }

    #endregion

    #region ISpatialAudioPlayer

    public void SetSpatialPosition(SpatialPosition position) => Position = position;

    #endregion

    #region IDisposable

    public void Dispose()
    {
        DisposeCount++;
        GC.SuppressFinalize(this);
    }

    #endregion
}