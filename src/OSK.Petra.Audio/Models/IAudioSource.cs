namespace OSK.Petra.Audio.Models;

public interface IAudioSource : IAudioChannel
{
    AudioDetails Details { get; }
}
