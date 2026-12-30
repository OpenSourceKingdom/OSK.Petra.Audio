using System;
using System.Collections.Generic;
using System.Linq;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Internal.Services;

internal class AudioGroup : AudioChannel, IAudioGroup
{
    #region Variables

    private readonly Dictionary<Guid, IAudioChannel> _channels = [];

    #endregion

    #region Constructors

    public AudioGroup(Guid id, AudioGroupName groupName)
        : this(id, groupName, null, null)
    {
        Name = groupName;
    }

    public AudioGroup(Guid id, IAudioGroupDescriptor descriptor)
        : this(id, descriptor.Name, descriptor.DisplayName, descriptor.Description)
    {

    }

    internal AudioGroup(Guid id, AudioGroupName groupName, string displayName, string description)
        : base(id)
    {
        Name = groupName;
        DisplayName = displayName;
        Description = description;
    }

    #endregion

    #region API

    public IEnumerable<IAudioGroup> GetAudioGroups()
        => _channels.Values.OfType<IAudioGroup>();

    public void MakeMaster()
    {
        IsMaster = true;
    }

    public void AddAudioChannel(IAudioChannel channel)
    {
        _channels[channel.Id] = channel;
        if (channel is AudioChannel audioChannel)
        {
            audioChannel.SetParentChannel(this);
        }
    }

    public void RemoveAudioChannel(IAudioChannel channel)
    {
        if (_channels.Remove(channel.Id) && channel is AudioChannel audioChannel)
        {
            audioChannel.SetParentChannel(null);
        }
    }

    #endregion

    #region IAudioGroup

    public AudioGroupName Name { get; }

    public string DisplayName { get; }

    public string Description { get; }

    public int TotalAudioChannels => _channels.Count;

    public bool IsMaster { get; private set; }

    public override bool IsPlaying => _channels.Values.Any(channel => channel.IsPlaying);

    public IEnumerable<IAudioSource> GetAudioSources()
        => _channels.Values.OfType<IAudioSource>();

    public override void Play()
    {
        foreach (var channel in _channels.Values)
        {
            channel.Play();
        }
    }

    public override void Reset()
    {
        foreach (var channel in _channels.Values)
        {
            channel.Reset();
        }
    }

    public override void Stop()
    {
        foreach (var channel in _channels.Values)
        {
            channel.Stop();
        }
    }

    public override void Dispose()
    {
        foreach (var channel in _channels.Values)
        {
            channel.Dispose();
        }
    }

    #endregion

    #region AudioChannel Overrides

    protected override void ApplyChannelMute()
    {
        foreach (var channel in _channels.Values)
        {
            channel.IsMuted = IsMuted;
        }
    }

    protected override void ApplyEffectiveVolume()
    {
        foreach (var channel in _channels.Values.OfType<AudioChannel>())
        {
            channel.RecalculateVolume();
        }
    }

    #endregion
}
