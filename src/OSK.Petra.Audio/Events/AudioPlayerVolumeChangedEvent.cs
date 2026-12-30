using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioPlayerVolumeChangedEvent(IAudioPlayer audioPlayer): AudioPlayerEvent(audioPlayer)
{
}
