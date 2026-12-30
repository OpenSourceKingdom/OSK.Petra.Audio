using System.Numerics;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio;

public class SpatialAudio3DConfigurationBuilder : SpatialAudioConfigurationBuilder<SpatialAudio3DConfigurationBuilder, Vector3>
{
    #region Constructors

    public SpatialAudio3DConfigurationBuilder(string resourcePath)
        : base(resourcePath)
    {
    }

    public SpatialAudio3DConfigurationBuilder(object asset)
        : base(asset)
    {
    }

    #endregion

    #region SpatialAudioConfigurationBuilder Overrides

    internal override AudioConfiguration Build()
    {
        return new AudioConfiguration()
        {
            GroupName = GroupName,
            AudioTarget = AudioTarget,
            AudioMode = SpatialAudioMode is null
                ? new SpatialPositionAudioMode<Vector3>()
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
