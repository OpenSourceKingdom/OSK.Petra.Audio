using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioChannelStopEvent(IAudioChannel channel)
    : AudioChannelEvent(channel)
{
}
