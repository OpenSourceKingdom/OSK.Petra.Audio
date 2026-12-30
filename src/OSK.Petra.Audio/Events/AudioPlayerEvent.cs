using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioPlayerEvent(IAudioPlayer audioPlayer)
{
    public IAudioPlayer AudioPlayer => audioPlayer;
}
