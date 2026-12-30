using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioChannelDisposedEvent(IAudioChannel channel)
    : AudioChannelEvent(channel)
{
}
