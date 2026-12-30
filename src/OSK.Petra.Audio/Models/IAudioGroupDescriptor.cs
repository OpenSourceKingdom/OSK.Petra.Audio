using OSK.Petra.Audio.Options;

namespace OSK.Petra.Audio.Models;

public interface IAudioGroupDescriptor
{
    AudioGroupName Name { get; }

    string DisplayName { get; }

    string Description { get; }

    AudioGroupOptions Options { get; }
}