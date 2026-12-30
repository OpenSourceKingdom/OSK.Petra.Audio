using System;
using System.Threading;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio;

public abstract class AudioConfigurationBuilder<TBuilder>
    where TBuilder : AudioConfigurationBuilder<TBuilder>
{
    #region Variables

    protected readonly AudioTarget AudioTarget;
    protected AudioGroupName? GroupName;
    protected AudioPersistence Persistence = AudioPersistence.Loop;
    protected CancellationToken CancellationToken = CancellationToken.None;
    protected bool AutoPlay;

    #endregion

    #region Constructors

    protected AudioConfigurationBuilder(string resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            throw new ArgumentException("A value is required.", nameof(resourcePath));
        }
        AudioTarget = new AudioPathTarget(resourcePath);
    }

    protected AudioConfigurationBuilder(object asset)
    {
        if (asset is null)
        {
            throw new ArgumentNullException(nameof(asset));
        }
        AudioTarget = new AudioAssetTarget(asset);
    }

    #endregion

    #region Helpers

    public TBuilder WithCancellation(CancellationToken cancellationToken)
    {
        CancellationToken = cancellationToken;
        return (TBuilder)this;
    }

    public TBuilder WithPersistence(AudioPersistence persistence)
    {
        Persistence = persistence;
        return (TBuilder)this;
    }

    public TBuilder WithGroup(AudioGroupName groupName)
    {
        GroupName = groupName;
        return (TBuilder)this;
    }

    public TBuilder AutoStart()
    {
        AutoPlay = true;
        return (TBuilder)this;
    }

    internal abstract AudioConfiguration Build();

    #endregion
}
