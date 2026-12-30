using System.Collections.Generic;
using OSK.Petra.Audio.Models;

namespace OSK.Petra.Audio.Ports;

public interface IAudioEngine
{
    IEnumerable<IAudioGroupDescriptor> GetAudioGroupDescriptors();

    IAudioPlayer CreateAudioPlayer(AudioConfiguration configuration);
}
