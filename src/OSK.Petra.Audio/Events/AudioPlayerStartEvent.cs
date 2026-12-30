using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioPlayerStartEvent(IAudioPlayer audioPlayer): AudioPlayerEvent(audioPlayer)
{
}
