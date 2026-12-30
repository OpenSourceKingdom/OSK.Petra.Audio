using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioChannelVolumeChangedEvent(IAudioChannel channel)
    : AudioChannelEvent(channel)
{
}
