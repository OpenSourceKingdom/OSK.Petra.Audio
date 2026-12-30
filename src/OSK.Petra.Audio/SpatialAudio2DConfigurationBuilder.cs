using System.Numerics;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio;

public class SpatialAudio2DConfigurationBuilder : SpatialAudioConfigurationBuilder<SpatialAudio2DConfigurationBuilder, Vector2>
{
    #region Constructors

    public SpatialAudio2DConfigurationBuilder(string resourcePath)
        : base(resourcePath)
    {
    }

    public SpatialAudio2DConfigurationBuilder(object asset)
        : base(asset)
    {
    }

    #endregion

    #region AudioConfigurationBuilder Overrides

    internal override AudioConfiguration Build()
    {
        return new AudioConfiguration()
        {
            GroupName = GroupName,
            AudioTarget = AudioTarget,
            AudioMode = SpatialAudioMode is null
                ? new SpatialPositionAudioMode<Vector2>()
                {
                    MaxDistance = MaxDistance,
                    Position = Position,
                }
                : SpatialAudioMode,
            AutoPlay = AutoPlay,
            Persistence = Persistence,
            CancellationToken = CancellationToken
        };
    }

    #endregion
}
