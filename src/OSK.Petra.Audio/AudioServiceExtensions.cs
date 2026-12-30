using System;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Audio;

public static class AudioServiceExtensions
{
    #region 3D AudioSource

    public static IAudioSource Create3DAudioSource(this IAudioService service, string resourcePath, Action<SpatialAudio3DConfigurationBuilder> configuratorAction)
    {
        if (configuratorAction is null)
        {
            throw new ArgumentNullException(nameof(configuratorAction));
        }

        var builder = new SpatialAudio3DConfigurationBuilder(resourcePath);
        configuratorAction(builder);

        return service.CreateAudioSource(builder.Build());
    }

    public static IAudioSource Create3DAudioSource(this IAudioService service, object asset, Action<SpatialAudio3DConfigurationBuilder> configuratorAction)
    {
        if (configuratorAction is null)
        {
            throw new ArgumentNullException(nameof(configuratorAction));
        }

        var builder = new SpatialAudio3DConfigurationBuilder(asset);
        configuratorAction(builder);

        return service.CreateAudioSource(builder.Build());
    }

    #endregion

    #region 2D AudioSource

    public static IAudioSource Create2DAudioSource(this IAudioService service, string resourcePath, Action<SpatialAudio2DConfigurationBuilder> configuratorAction)
    {
        if (configuratorAction is null)
        {
            throw new ArgumentNullException(nameof(configuratorAction));
        }

        var builder = new SpatialAudio2DConfigurationBuilder(resourcePath);
        configuratorAction(builder);

        return service.CreateAudioSource(builder.Build());
    }

    public static IAudioSource Create2DAudioSource(this IAudioService service, object asset, Action<SpatialAudio2DConfigurationBuilder> configuratorAction)
    {
        if (configuratorAction is null)
        {
            throw new ArgumentNullException(nameof(configuratorAction));
        }

        var builder = new SpatialAudio2DConfigurationBuilder(asset);
        configuratorAction(builder);

        return service.CreateAudioSource(builder.Build());
    }

    #endregion

    #region NonSpatial AudioSource

    public static IAudioSource CreateNonSpatialAudioSource(this IAudioService service, string resourcePath, Action<NonSpatialAudioConfigurationBuilder> configuratorAction)
    {
        if (configuratorAction is null)
        {
            throw new ArgumentNullException(nameof(configuratorAction));
        }

        var builder = new NonSpatialAudioConfigurationBuilder(resourcePath);
        configuratorAction(builder);

        return service.CreateAudioSource(builder.Build());
    }

    public static IAudioSource CreateNonSpatialAudioSource(this IAudioService service, object asset, Action<NonSpatialAudioConfigurationBuilder> configuratorAction)
    {
        if (configuratorAction is null)
        {
            throw new ArgumentNullException(nameof(configuratorAction));
        }

        var builder = new NonSpatialAudioConfigurationBuilder(asset);
        configuratorAction(builder);

        return service.CreateAudioSource(builder.Build());
    }

    #endregion
}
