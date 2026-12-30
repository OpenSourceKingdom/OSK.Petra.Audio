using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioPlayerStopEvent(IAudioPlayer audioPlayer) : AudioPlayerEvent(audioPlayer)
{
}
