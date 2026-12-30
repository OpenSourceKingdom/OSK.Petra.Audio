using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio;

public abstract class SpatialAudioConfigurationBuilder<TBuilder, TVector> : AudioConfigurationBuilder<TBuilder>
    where TBuilder : SpatialAudioConfigurationBuilder<TBuilder, TVector>
{
    #region Variables

    protected float MaxDistance = 10;
    protected TVector Position;
    protected SpatialAudioMode<TVector> SpatialAudioMode;

    #endregion

    #region Constructors

    protected SpatialAudioConfigurationBuilder(string resourcePath)
        : base(resourcePath)
    {
    }

    protected SpatialAudioConfigurationBuilder(object asset)
        : base(asset)
    {
    }

    #endregion

    #region Helpers

    public TBuilder SetDistance(float distance)
    {
        MaxDistance = distance;
        return (TBuilder)this;
    }

    public TBuilder WithSpatialPosition(TVector position)
    {
        Position = position;
        return (TBuilder)this;
    }

    public TBuilder UseSpatialMode(SpatialAudioMode<TVector> customMode)
    {
        SpatialAudioMode = customMode;
        return (TBuilder)this;
    }

    #endregion
}
