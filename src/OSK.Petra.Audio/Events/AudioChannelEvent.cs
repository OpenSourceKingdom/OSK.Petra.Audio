using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public abstract class AudioChannelEvent(IAudioChannel channel)
{
    public IAudioChannel Channel { get; } = channel;
}
