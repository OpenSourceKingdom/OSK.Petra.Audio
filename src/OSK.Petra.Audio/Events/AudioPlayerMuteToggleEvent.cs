using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Events;

public class AudioPlayerMuteToggleEvent(IAudioPlayer audioPlayer, bool muted) : AudioPlayerEvent(audioPlayer)
{
    public bool Muted => muted;
}
