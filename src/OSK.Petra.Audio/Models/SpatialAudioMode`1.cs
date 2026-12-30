namespace OSK.Petra.Audio.Models;

public abstract class SpatialAudioMode<TVector> : SpatialAudioMode
{
    public abstract TVector GetPosition();
}
