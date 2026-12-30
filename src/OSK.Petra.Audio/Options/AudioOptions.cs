using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Options;

public class AudioOptions
{
    public int? MaxConcurrentAudioSources { get; set; }

    public AudioDisposalStrategy DisposalStrategy { get; set; }
}
