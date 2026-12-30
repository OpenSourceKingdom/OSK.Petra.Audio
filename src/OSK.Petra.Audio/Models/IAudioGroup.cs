using System.Collections.Generic;

namespace OSK.Petra.Audio.Models;

public interface IAudioGroup: IAudioChannel
{
    AudioGroupName Name { get; }

    string DisplayName { get; }

    string Description { get; }

    int TotalAudioChannels { get; }

    bool IsMaster { get; }

    IEnumerable<IAudioSource> GetAudioSources();
}
