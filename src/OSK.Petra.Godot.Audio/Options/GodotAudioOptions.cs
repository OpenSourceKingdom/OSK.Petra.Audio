using OSK.Petra.Audio.Models;

namespace OSK.Petra.Godot.Audio.Options;

public class GodotAudioOptions
{
    public int? MaxConcurrentAudioSources { get; set; }

    public AudioDisposalStrategy AudioDisposalStrategy { get; set; }
}
