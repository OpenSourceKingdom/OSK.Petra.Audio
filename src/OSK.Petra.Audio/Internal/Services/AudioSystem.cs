using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Audio.Models;
using OSK.Petra.Audio.Options;
using OSK.Petra.Audio.Ports;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OSK.Petra.Audio.Internal.Services;

internal partial class AudioSystem : IAudioSystem, IDisposable
{
    #region Variables

    private readonly IAudioEngine _engine;
    private readonly ILogger<AudioSystem> _logger;
    private readonly int _maxVoices;
    private readonly AudioLimitStrategy _limitStrategy;

    // Master is always the first
    private readonly List<AudioGroup> _groups = [];
    private readonly AudioGroupCollection _groupCollection;

    // In the order they were started, so the first one is the oldest
    private readonly List<AudioVoice> _activeVoices = [];

    // Every voice that uses something of the engine, including those that wait to be played
    private readonly HashSet<AudioVoice> _voices = [];
    private readonly List<AudioVoice> _updatingVoices = [];
    private readonly Dictionary<AudioName, TimeSpan> _lastStartTimes = [];
    private TimeSpan _time;

    // The last error of each audio and group, so that one that repeats every frame is only logged once
    private readonly Dictionary<AudioName, string> _audioErrors = [];
    private readonly Dictionary<AudioGroupName, string> _groupErrors = [];

    // Those with a volume above 1, which are only logged once because sliders and sound effects would repeat it all the time
    private readonly HashSet<AudioName> _tooLoudAudio = [];
    private readonly HashSet<AudioGroupName> _tooLoudGroups = [];

    #endregion

    #region Constructors

    public AudioSystem(IAudioEngine engine, IOptions<AudioOptions> options, ILogger<AudioSystem> logger)
    {
        _engine = engine;
        _logger = logger;
        _maxVoices = Math.Min(options.Value.MaxVoices, engine.MaxVoices ?? int.MaxValue);
        _limitStrategy = options.Value.LimitStrategy;
        if (_maxVoices < 1)
        {
            throw new InvalidOperationException($"At least one voice must be able to play at once, but the limit is {_maxVoices}.");
        }

        _groupCollection = new AudioGroupCollection(_groups);
        var names = new HashSet<AudioGroupName>();
        foreach (var definition in engine.Groups)
        {
            ValidateGroup(definition, names);
            _groups.Insert(definition.Name == AudioGroupName.Master ? 0 : _groups.Count, new AudioGroup(definition, this));
        }

        if (!names.Contains(AudioGroupName.Master))
        {
            _groups.Insert(0, new AudioGroup(new MasterAudioGroupDefinition(), this));
        }

        foreach (var group in _groups)
        {
            CheckVolume(group.Name, group.Definition.DefaultVolume);
            ApplyGroup(group);
        }
    }

    #endregion

    #region IAudioSystem

    public IAudioGroupCollection Groups => _groupCollection;

    public Output<IAudioVoice> CreateVoice(IAudioDefinition audio, AudioVoiceOptions? options = null)
    {
        var validateOutput = Validate(audio);
        if (!validateOutput.IsSuccessful)
        {
            return FailAudio(audio?.Name ?? default, validateOutput).As<IAudioVoice>();
        }

        options ??= new AudioVoiceOptions();
        var voice = new AudioVoice(audio, _groupCollection.Find(audio.Group)!, this, ShouldRelease(audio, options), options.CancellationToken);
        var output = Initialize(voice, options);

        return output.IsSuccessful ? Out.Success<IAudioVoice>(voice) : output.As<IAudioVoice>();
    }

    public Output<ISpatialAudioVoice> CreateVoice(IAudioDefinition audio, AudioPlacement placement, AudioVoiceOptions? options = null)
    {
        var validateOutput = Validate(audio);
        if (!validateOutput.IsSuccessful)
        {
            return FailAudio(audio?.Name ?? default, validateOutput).As<ISpatialAudioVoice>();
        }

        var position = placement?.Position ?? placement?.Target?.GetSpatialPosition();
        if (position is null)
        {
            return FailAudio(audio.Name, Out.InvalidRequest("It has no placement, or the target it should follow has already been removed.")).As<ISpatialAudioVoice>();
        }

        options ??= new AudioVoiceOptions();
        var voice = new SpatialAudioVoice(audio, _groupCollection.Find(audio.Group)!, this, ShouldRelease(audio, options), options.CancellationToken,
            position.Value, placement!.Target);
        var output = Initialize(voice, options);

        return output.IsSuccessful ? Out.Success<ISpatialAudioVoice>(voice) : output.As<ISpatialAudioVoice>();
    }

    public void PauseGroups(params AudioGroupName[] groups) => SetPaused(groups, isPaused: true);

    public void ResumeGroups(params AudioGroupName[] groups) => SetPaused(groups, isPaused: false);

    public void Update(TimeSpan deltaTime)
    {
        _time += deltaTime;

        // A copy, because voices are removed when they end
        _updatingVoices.Clear();
        _updatingVoices.AddRange(_activeVoices);
        foreach (var voice in _updatingVoices)
        {
            (voice as SpatialAudioVoice)?.FollowTarget();
            if (!voice.HasReachedEnd)
            {
                continue;
            }

            if (voice.Audio.IsLooping)
            {
                Repeat(voice);
            }
            else
            {
                voice.End(AudioState.Finished);
            }
        }
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        foreach (var voice in _voices.ToArray())
        {
            voice.Dispose();
        }
    }

    #endregion

    #region Api

    /// <summary>
    /// Starts a voice that isn't active, if the limits and repeat delay allow it.
    /// </summary>
    public Output Start(AudioVoice voice)
    {
        // Not an error, because code that's still running while its level is unloaded is normal
        if (voice.IsCancelled)
        {
            voice.Cancel();
            return Out.Success();
        }
        if (voice.IsReleased)
        {
            return FailAudio(voice.Name, Out.InvalidRequest(
                $"Its voice was already released. Turn off {nameof(AudioVoiceOptions)}.{nameof(AudioVoiceOptions.ReleaseWhenEnded)} to play a voice again."));
        }

        var positionOutput = voice.UpdateSpatialPosition();
        if (!positionOutput.IsSuccessful)
        {
            voice.ReleasePlayer();
            return FailAudio(voice.Name, positionOutput);
        }

        if (IsWithinRepeatDelay(voice) || !TryMakeRoom(voice, out var replacedVoice))
        {
            voice.Skip();
            return Out.Success();
        }

        var startOutput = voice.Start(_engine);
        if (!startOutput.IsSuccessful)
        {
            return FailAudio(voice.Name, startOutput);
        }

        // The other voice is only replaced now, so that audio that can't be played doesn't cut it off
        replacedVoice?.End(AudioState.Interrupted);

        _activeVoices.Add(voice);
        _lastStartTimes[voice.Name] = _time;
        _audioErrors.Remove(voice.Name);

        return Out.Success();
    }

    public void AddVoice(AudioVoice voice) => _voices.Add(voice);

    public void RemoveVoice(AudioVoice voice)
    {
        _voices.Remove(voice);
        _activeVoices.Remove(voice);
    }

    /// <summary>
    /// Gets a copy of the active voices of a group, so that they can be stopped while going through them.
    /// </summary>
    public AudioVoice[] GetActiveVoices(AudioGroup group)
        => [.. _activeVoices.Where(voice => group.IsMaster || voice.Group == group)];

    public AudioInformation? GetInformation(IAudioDefinition audio)
    {
        var output = _engine.GetInformation(audio);
        if (output.IsSuccessful)
        {
            return output.Data;
        }

        FailAudio(audio.Name, output);

        return null;
    }

    public bool IsEveryGroupPaused()
    {
        var pausableGroups = GetPausableGroups();

        return pausableGroups.Any() && pausableGroups.All(group => group.IsPaused);
    }

    /// <summary>
    /// Tells the engine about the volume and mute of a group.
    /// </summary>
    public void ApplyGroup(AudioGroup group)
    {
        var output = _engine.ApplyGroup(group);
        if (output.IsSuccessful)
        {
            _groupErrors.Remove(group.Name);
        }
        else
        {
            FailGroup(group.Name, output.GetErrorString());
        }
    }

    /// <summary>
    /// Logs the error of a group, unless it's the same as the last one.
    /// </summary>
    public void FailGroup(AudioGroupName name, string error)
    {
        if (!_groupErrors.TryGetValue(name, out var lastError) || lastError != error)
        {
            _groupErrors[name] = error;
            LogGroupFailedWarning(_logger, name, error);
        }
    }

    /// <summary>
    /// Logs the error of an audio, unless it's the same as the last one.
    /// </summary>
    public Output FailAudio(AudioName name, Output output)
    {
        var error = output.GetErrorString();
        if (!_audioErrors.TryGetValue(name, out var lastError) || lastError != error)
        {
            _audioErrors[name] = error;
            LogAudioFailedWarning(_logger, name, error);
        }

        return output;
    }

    /// <summary>
    /// Logs a volume of an audio that's above 1, because it was probably meant to be a percentage.
    /// </summary>
    public void CheckVolume(AudioName name, float volume)
    {
        if (volume > 1 && _tooLoudAudio.Add(name))
        {
            LogAudioTooLoudWarning(_logger, name, volume);
        }
    }

    /// <summary>
    /// Logs a volume of a group that's above 1, because it was probably meant to be a percentage.
    /// </summary>
    public void CheckVolume(AudioGroupName name, float volume)
    {
        if (volume > 1 && _tooLoudGroups.Add(name))
        {
            LogGroupTooLoudWarning(_logger, name, volume);
        }
    }

    #endregion

    #region Helpers

    // Looping audio only ends when the game stops it, and may be needed again
    private static bool ShouldRelease(IAudioDefinition audio, AudioVoiceOptions options) => options.ReleaseWhenEnded ?? !audio.IsLooping;

    private Output Initialize(AudioVoice voice, AudioVoiceOptions options)
    {
        voice.Volume = options.Volume;
        voice.PlaybackTime = options.PlaybackTime;
        if (options.StartImmediately || voice.IsCancelled)
        {
            // It only gets a player if the limits allow it to start
            return Start(voice);
        }

        var output = voice.PreparePlayer(_engine);

        return output.IsSuccessful ? output : FailAudio(voice.Name, output);
    }

    private void Repeat(AudioVoice voice)
    {
        var output = voice.Repeat();
        if (!output.IsSuccessful)
        {
            FailAudio(voice.Name, output);
            voice.End(AudioState.Interrupted);
        }
    }

    private static void ValidateGroup(IAudioGroupDefinition? group, HashSet<AudioGroupName> names)
    {
        if (group is null || string.IsNullOrWhiteSpace(group.Name))
        {
            throw new InvalidOperationException("An audio group is empty or has no name.");
        }
        if (!names.Add(group.Name))
        {
            throw new InvalidOperationException($"There's more than one audio group named {group.Name}.");
        }
        if (float.IsNaN(group.DefaultVolume))
        {
            throw new InvalidOperationException($"The default volume of the audio group {group.Name} must be a number.");
        }
        if (group.Name == AudioGroupName.Master && group.MaxVoices is not null)
        {
            throw new InvalidOperationException($"The audio group {group.Name} can't have its own limit. Use {nameof(AudioOptions)}.{nameof(AudioOptions.MaxVoices)} instead.");
        }
        if (group.MaxVoices < 1)
        {
            throw new InvalidOperationException($"The limit of the audio group {group.Name} must be at least 1.");
        }
    }

    private Output Validate(IAudioDefinition? audio)
    {
        // Engines can still pass null, such as for a field that was forgotten in the inspector
        if (audio is null)
        {
            return Out.InvalidRequest("No audio was given. Check that it's set.");
        }
        if (string.IsNullOrWhiteSpace(audio.Name))
        {
            return Out.InvalidRequest("It has no name.");
        }
        if (audio.Group == AudioGroupName.Master)
        {
            return Out.InvalidRequest($"The group {audio.Group} holds other groups, so it can't have audio.");
        }
        if (_groupCollection.Find(audio.Group) is null)
        {
            return Out.DataNotFound($"Its group \"{audio.Group}\" doesn't exist.");
        }
        if (audio.MaxVoices < 1)
        {
            return Out.InvalidRequest("Its limit must be at least 1.");
        }

        return Out.Success();
    }

    private IEnumerable<AudioGroup> GetPausableGroups() => _groups.Where(group => !group.IsMaster && group.Definition.AllowPausing);

    private bool IsWithinRepeatDelay(AudioVoice voice)
        => _lastStartTimes.TryGetValue(voice.Name, out var startTime) && _time - startTime < voice.Audio.RepeatDelay;

    /// <summary>
    /// Finds out whether a voice fits within every limit, and which other voice it has to replace for that.
    /// </summary>
    private bool TryMakeRoom(AudioVoice voice, out AudioVoice? replacedVoice)
    {
        var group = voice.Group.Definition;

        // From narrow to wide, because replacing a voice at one limit also makes room at the wider ones
        if (IsFull(voice.Audio.MaxVoices, active => active.Name == voice.Name, out replacedVoice))
        {
            return CanReplace(replacedVoice, voice, group.LimitStrategy);
        }
        if (IsFull(group.MaxVoices, active => active.Group == voice.Group, out replacedVoice))
        {
            return CanReplace(replacedVoice, voice, group.LimitStrategy);
        }
        if (IsFull(_maxVoices, _ => true, out replacedVoice))
        {
            return CanReplace(replacedVoice, voice, _limitStrategy);
        }

        return true;
    }

    private bool IsFull(int? limit, Func<AudioVoice, bool> isCounted, out AudioVoice? leastImportantVoice)
    {
        leastImportantVoice = null;
        if (limit is null)
        {
            return false;
        }

        var count = 0;
        AudioVoice? candidate = null;
        foreach (var voice in _activeVoices.Where(isCounted))
        {
            count++;

            // Only a lower priority is better, so the oldest one is kept if they're equal
            if (candidate is null || voice.Priority < candidate.Priority)
            {
                candidate = voice;
            }
        }

        if (count < limit)
        {
            return false;
        }

        leastImportantVoice = candidate;
        return true;
    }

    private static bool CanReplace(AudioVoice? active, AudioVoice added, AudioLimitStrategy strategy)
        // There's nothing to replace if a limit was changed to 0 after the setup was checked
        => active is not null
            && (active.Priority < added.Priority || (active.Priority == added.Priority && strategy is AudioLimitStrategy.RemoveOldest));

    private void SetPaused(AudioGroupName[] names, bool isPaused)
    {
        // Every name is looked up first, so that nothing changes if one of them is wrong
        AudioGroup[] groups = [.. names.Select(name => _groupCollection[name])];
        if (groups.Length is 0 || groups.Any(group => group.IsMaster))
        {
            groups = [.. GetPausableGroups()];
        }

        foreach (var group in groups)
        {
            if (group.Definition.AllowPausing)
            {
                group.ChangePaused(isPaused);
            }
            else
            {
                FailGroup(group.Name, "It doesn't allow pausing.");
            }
        }
        foreach (var voice in _activeVoices)
        {
            voice.ApplyPause();
        }
    }

    #endregion

    #region Logging

    [LoggerMessage(eventId: 1, level: LogLevel.Warning, "The audio \"{audioName}\" can't be used. Error: {error}")]
    private static partial void LogAudioFailedWarning(ILogger logger, AudioName audioName, string error);

    [LoggerMessage(eventId: 2, level: LogLevel.Warning, "The audio group \"{groupName}\" couldn't be used. Error: {error}")]
    private static partial void LogGroupFailedWarning(ILogger logger, AudioGroupName groupName, string error);

    [LoggerMessage(eventId: 3, level: LogLevel.Warning, "The volume of the audio \"{audioName}\" was set to {volume}, but volumes are from 0 to 1. It plays at 1.")]
    private static partial void LogAudioTooLoudWarning(ILogger logger, AudioName audioName, float volume);

    [LoggerMessage(eventId: 4, level: LogLevel.Warning, "The volume of the audio group \"{groupName}\" was set to {volume}, but volumes are from 0 to 1. It plays at 1.")]
    private static partial void LogGroupTooLoudWarning(ILogger logger, AudioGroupName groupName, float volume);

    #endregion
}
