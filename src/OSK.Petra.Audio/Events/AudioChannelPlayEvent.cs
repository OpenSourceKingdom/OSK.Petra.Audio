using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioChannelPlayEvent(IAudioChannel channel)
    : AudioChannelEvent(channel)
{
}
