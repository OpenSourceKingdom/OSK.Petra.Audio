namespace OSK.Petra.Audio.Models;

public class SpatialPositionAudioMode<TVector> : SpatialAudioMode<TVector>
{
    public TVector Position { get; set; }

    public override TVector GetPosition() => Position;
}
