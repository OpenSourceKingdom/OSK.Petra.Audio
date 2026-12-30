using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using OSK.Petra.Audio.Events;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;

namespace OSK.Petra.Audio.Internal.Services;

internal partial class AudioService : IAudioService
{
    #region Nested

    private record class AudioGroupContext(AudioGroup AudioGroup, AudioGroupOptions Options);

    #endregion

    #region Variables

    private readonly IAudioEngine _audioEngine;
    private readonly IOptions<AudioOptions> _options;
    private readonly ILogger<AudioService> _logger;

    private readonly Dictionary<AudioGroupName, AudioGroupContext> _audioGroupContexts;
    private readonly AudioGroupName _defaultAudioGroupName;

    #endregion

    #region Constructors

    public AudioService(IAudioEngine audioEngine, IOptions<AudioOptions> audioOptions,
        ILogger<AudioService> logger)
    {
        if (audioEngine is null)
        {
            throw new ArgumentNullException(nameof(audioEngine));
        }
        if (audioOptions is null)
        {
            throw new ArgumentNullException(nameof(audioOptions));
        }
        if (logger is null)
        {
            throw new ArgumentNullException(nameof(logger));
        }

        _audioEngine = audioEngine;
        _options = audioOptions;
        _logger = logger;

        var descriptors = audioEngine.GetAudioGroupDescriptors();

        var contextLookupDefaultTuple = CreateAudioGroupContextLookup([.. descriptors]);
        _audioGroupContexts = contextLookupDefaultTuple.AudioGroupLookup;
        _defaultAudioGroupName = contextLookupDefaultTuple.DefaultGroup.Name;
    }

    #endregion

    #region IAudioService

    public IAudioSource CreateAudioSource(AudioConfiguration configuration)
    {
        if (configuration is null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        switch (configuration.AudioTarget)
        {
            case null:
                throw new InvalidOperationException("Unable to create an audio source without a valid audio target.");
            case AudioAssetTarget assetTarget:
                if (assetTarget.AudioAsset is null)
                {
                    throw new InvalidOperationException("Unable to create an audio source targeting an asset without an asset being set.");
                }
                break;
            case AudioPathTarget pathTarget:
                if (string.IsNullOrWhiteSpace(pathTarget.ResourcePath))
                {
                    throw new InvalidOperationException("Unable to create an audio source targeting a path without a resource path being set.");
                }
                break;
        }

        if (configuration.AudioMode is null)
        {
            LogBadAudioModeWarningMessage(_logger, "Universal");
            configuration.AudioMode = new NonSpatialAudioMode();
        }

        configuration.GroupName = !configuration.GroupName.HasValue || string.IsNullOrWhiteSpace(configuration.GroupName.Value.Name)
            ? _defaultAudioGroupName
            : configuration.GroupName;

        if (!_audioGroupContexts.TryGetValue(configuration.GroupName.Value, out var audioGroupContext))
        {
            LogBadAudioGroupNameWarningMessage(_logger, configuration.GroupName.Value, _defaultAudioGroupName);
            configuration.GroupName = _defaultAudioGroupName;
            audioGroupContext = _audioGroupContexts[configuration.GroupName.Value];
        }

        if (audioGroupContext.Options.MaxConcurrentAudio.HasValue && audioGroupContext.AudioGroup.TotalAudioChannels >= audioGroupContext.Options.MaxConcurrentAudio)
        {
            var earliestGroupAudio = GetAudioSourceForDisposing(audioGroupContext.AudioGroup.GetAudioSources(), _options.Value.DisposalStrategy);
            if (earliestGroupAudio is not null)
            {
                LogMaxAudioSourceInformationMessage(_logger, _options.Value.MaxConcurrentAudioSources.Value, earliestGroupAudio.Id, earliestGroupAudio.Details.GroupName);
                earliestGroupAudio.Dispose();
            }
        }

        if (_options.Value.MaxConcurrentAudioSources.HasValue && _audioGroupContexts.Values.Sum(context => context.AudioGroup.TotalAudioChannels) >= _options.Value.MaxConcurrentAudioSources.Value)
        {
            var earliestAudioSource = _audioGroupContexts.Values.Select(context => GetAudioSourceForDisposing(context.AudioGroup.GetAudioSources(), _options.Value.DisposalStrategy))
                                                         .Where(source => source is not null)
                                                         .OrderBy(source => source.Details.CreatedTime)
                                                         .FirstOrDefault();

            if (earliestAudioSource is not null)
            {
                LogMaxAudioSourceInformationMessage(_logger, _options.Value.MaxConcurrentAudioSources.Value, earliestAudioSource.Id, earliestAudioSource.Details.GroupName);
                earliestAudioSource.Dispose();
            }
        }

        var audioPlayer = _audioEngine.CreateAudioPlayer(configuration);
        var audioSource = new AudioSource(Guid.NewGuid(), audioPlayer, new AudioDetails(configuration.GroupName.Value, configuration.Persistence, configuration.AudioMode), 
            configuration.CancellationToken);
        audioSource.OnChannelEvent += RemoveAudioSource;
        audioSource.Volume = 1;

        configuration.CancellationToken.Register(() => audioSource.Dispose());
        audioGroupContext.AudioGroup.AddAudioChannel(audioSource);

        if (configuration.AutoPlay)
        {
            audioSource.Play();
        }

        return audioSource;
    }

    public void SetAudioVolume(AudioGroupName groupName, float volume)
    {
        if (_audioGroupContexts.TryGetValue(groupName, out var context))
        {
            if (volume > 1)
            {
                volume /= 100;
            }
            var normalizedVolume = Math.Clamp(volume, 0, 1);
            context.AudioGroup.Volume = normalizedVolume;
        }
    }

    public void ToggleMute(AudioGroupName groupName, bool mute)
    {
        if (_audioGroupContexts.TryGetValue(groupName, out var context))
        {
            context.AudioGroup.IsMuted = mute;
        }
    }

    public IEnumerable<IAudioGroup> GetAudioGroups(bool includeMasterAudioGroup)
        => _audioGroupContexts.Values.Where(context => includeMasterAudioGroup || !context.AudioGroup.IsMaster).Select(context => context.AudioGroup);

    public void ToggleAudioPause(AudioGroupName groupName, bool pause)
    {
        if (!_audioGroupContexts.TryGetValue(groupName, out var audioGroupContext))
        {
            return;
        }

        var pausableAudioGroups = audioGroupContext.AudioGroup
                                                  .GetAudioGroups()
                                                  .Where(group => _audioGroupContexts[group.Name].Options.IsPausable);

        foreach (var audioGroup in pausableAudioGroups)
        {
            if (pause)
            {
                audioGroup.Stop();
            }
            else
            {
                audioGroup.Play();
            }
        }
    }

    #endregion

    #region Helpers

    private IAudioSource GetAudioSourceForDisposing(IEnumerable<IAudioSource> audioSources, AudioDisposalStrategy disposalStrategy)
        => disposalStrategy switch
        {
            AudioDisposalStrategy.Earliest => audioSources.OrderBy(channel => channel.Details.CreatedTime).FirstOrDefault(),
            _ => audioSources.OrderByDescending(channel => channel.Details.CreatedTime).FirstOrDefault()
        };

    private void RemoveAudioSource(AudioChannelEvent channelEvent)
    {
        if (channelEvent is AudioChannelDisposedEvent disposedEvent && disposedEvent.Channel is AudioSource audioSource
                && _audioGroupContexts.TryGetValue(audioSource.Details.GroupName, out var audioGroup))
        {
            audioGroup.AudioGroup.RemoveAudioChannel(audioSource);
        }
    }

    private static (Dictionary<AudioGroupName, AudioGroupContext> AudioGroupLookup, AudioGroup DefaultGroup) CreateAudioGroupContextLookup(IAudioGroupDescriptor[] groupDescriptors)
    {
        var lookup = new Dictionary<AudioGroupName, AudioGroupContext>();

        AudioGroup defaultGroup = null;
        AudioGroup masterGroup = null;
        foreach (var descriptor in groupDescriptors)
        {
            var audioGroup = new AudioGroup(Guid.NewGuid(), descriptor);

            defaultGroup = defaultGroup is null && descriptor.Options.IsDefault
                ? audioGroup
                : null;

            if (masterGroup is null && descriptor.Options.IsMaster)
            {
                audioGroup.MakeMaster();
                masterGroup = audioGroup;
            }

            lookup[audioGroup.Name] = new AudioGroupContext(audioGroup, descriptor.Options);            
        }

        if (lookup.Count is 0)
        {
            var audioGroup = new AudioGroup(Guid.NewGuid(), DefaultAudioGroupNames.Default);
            audioGroup.MakeMaster();
            masterGroup = audioGroup;

            lookup[audioGroup.Name] = new AudioGroupContext(audioGroup, AudioGroupOptions.GetDefaultOptions());
        }
        else if (masterGroup is null)
        {
            if (lookup.Count is 1)
            {
                masterGroup = lookup.Values.First().AudioGroup;
            }
            else
            {
                masterGroup = new AudioGroup(Guid.NewGuid(), DefaultAudioGroupNames.Master);
                lookup[masterGroup.Name] = new AudioGroupContext(masterGroup, AudioGroupOptions.GetDefaultOptions());
            }

            masterGroup.MakeMaster();
        }
        
        defaultGroup ??= masterGroup;

        foreach (var groupContext in lookup.Values.Where(group => group.AudioGroup != masterGroup))
        {
            masterGroup.AddAudioChannel(groupContext.AudioGroup);
        }

        return (lookup, defaultGroup);
    }

    #endregion

    #region Logging

    [LoggerMessage(eventId: 1, LogLevel.Warning, message: "Unable to assign audio asset to audio group {groupName} because the group is not a valid registered group. Assigning to {defaultGroupName} instead.")]
    private static partial void LogBadAudioGroupNameWarningMessage(ILogger logger, AudioGroupName groupName, AudioGroupName defaultGroupName);

    [LoggerMessage(eventId: 2, LogLevel.Information, message: "The max limit of concurrent audio sources ({conncurrentAudioSourcesMax}) has been reached. Removing audio {audioId} from audio group {groupName}.")]
    private static partial void LogMaxAudioSourceInformationMessage(ILogger logger, int conncurrentAudioSourcesMax, Guid audioId, AudioGroupName groupName);

    [LoggerMessage(eventId: 3, LogLevel.Warning, message: "No audio mode was set for the audio, defaulting to {audioMode}")]
    private static partial void LogBadAudioModeWarningMessage(ILogger logger, string audioMode);

    #endregion
}