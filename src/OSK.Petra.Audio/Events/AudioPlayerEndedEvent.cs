using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioPlayerEndedEvent(IAudioPlayer audioPlayer): AudioPlayerEvent(audioPlayer)
{
}
