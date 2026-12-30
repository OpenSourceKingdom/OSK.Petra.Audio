using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioChannelMuteToggledEvent(IAudioChannel channel)
    : AudioChannelEvent(channel)
{
}
