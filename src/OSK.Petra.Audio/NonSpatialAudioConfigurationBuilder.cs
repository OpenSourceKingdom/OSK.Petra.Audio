using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio;

public class NonSpatialAudioConfigurationBuilder : AudioConfigurationBuilder<NonSpatialAudioConfigurationBuilder>
{
    #region Constructors

    public NonSpatialAudioConfigurationBuilder(string resourcePath)
        : base(resourcePath)
    {
    }

    public NonSpatialAudioConfigurationBuilder(object asset)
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
            AudioMode = new NonSpatialAudioMode(),
            AutoPlay = AutoPlay,
            Persistence = Persistence,
            CancellationToken = CancellationToken
        };
    }

    #endregion
}
